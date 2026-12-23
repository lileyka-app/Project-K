using System.Diagnostics;
using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using ProjectK.Common.Contracts.IdentityModule;
using ProjectK.Common.Extensions;
using ProjectK.Common.Options.IdentityModule;
using ProjectK.Common.Rules.IdentityModule;
using ProjectK.Common.Rules.Shared;
using Serilog.Context;
using static ProjectK.Infrastructure.Integrations.Logging.ActivityLogRules;

namespace ProjectK.Infrastructure.Integrations.Logging;

public sealed partial class ActivityLogService : IActivityLogService
{
    private readonly ILogger<ActivityLogService> _logger;
    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly IMemoryCache _cache;
    private readonly SecurityMonitoringOptions _options;
    private readonly Lock _cacheLock = new();

    public ActivityLogService(
        ILogger<ActivityLogService> logger,
        IHttpContextAccessor httpContextAccessor,
        IMemoryCache cache,
        IOptions<SecurityMonitoringOptions> options)
    {
        _logger = logger;
        _httpContextAccessor = httpContextAccessor;
        _cache = cache;
        _options = options.Value;
    }

    public void LogAudit(
        string action,
        Guid? actorUserId = null,
        Guid? targetUserId = null,
        string? email = null,
        string? newEmail = null,
        string? reason = null)
    {
        var context = BuildContext();
        var actorId = actorUserId?.ToString() ?? context.UserId;

        using (LogContext.PushProperty("EventType", "Audit.Action"))
        using (LogContext.PushProperty("Action", action))
        {
            var payload = new
            {
                Action = action,
                ActorUserId = actorId,
                TargetUserId = targetUserId?.ToString(),
                Email = MaskEmail(email),
                EmailHash = ShortHash(email),
                NewEmail = MaskEmail(newEmail),
                NewEmailHash = ShortHash(newEmail),
                Ip = MaskIp(context.Ip),
                UserAgentHash = ShortHash(context.UserAgent),
                // The client as it names itself, only for a request nobody signed in made: it is what
                // tells a scanner (zgrab, python-requests) from a browser; for a person the hash is enough.
                UserAgent = context.UserId == null ? Shorten(context.UserAgent, MaxUserAgentLength) : null,
                Host = context.Host,
                Path = context.Path,
                Query = Shorten(context.Query, MaxQueryLength),
                Method = context.Method,
                TraceId = context.TraceId,
                RequestId = context.RequestId,
                Reason = reason
            };

            LogAuditAction(_logger, action, payload);
        }
    }

    public void TrackFailedLogin(string email)
    {
        if (string.IsNullOrWhiteSpace(email))
        {
            return;
        }

        var context = BuildContext();
        var key = BuildAttemptKey("login", email, context.Ip);
        if (TryIncrementCounter(key, _options.FailedLoginThreshold, _options.FailedLoginWindow, out var count))
        {
            LogSuspicious(
                action: "Auth.LoginFailedThreshold",
                context: context,
                details: new SecurityEventDetails(
                    Email: email,
                    Count: count,
                    Reason: "Failed login attempts exceeded threshold."));
        }
    }

    public void TrackFailedMfa(string email)
    {
        if (string.IsNullOrWhiteSpace(email))
        {
            return;
        }

        var context = BuildContext();
        var key = BuildAttemptKey("mfa", email, context.Ip);
        if (TryIncrementCounter(key, _options.FailedMfaThreshold, _options.FailedMfaWindow, out var count))
        {
            LogSuspicious(
                action: "Auth.MfaFailedThreshold",
                context: context,
                details: new SecurityEventDetails(
                    Email: email,
                    Count: count,
                    Reason: "Failed MFA attempts exceeded threshold."));
        }
    }

    public void ReportRateLimitRejection(string? policyName)
    {
        var context = BuildContext();
        LogSuspicious(
            action: "RateLimit.Rejected",
            context: context,
            details: new SecurityEventDetails(
                Reason: policyName == null
                    ? "Rate limit rejected request."
                    : $"Rate limit policy '{policyName}' rejected request.",
                PolicyName: policyName));
    }

    public void ReportGeoBlocked(string ip, string? countryCode)
    {
        var context = BuildContext(ip);
        LogSuspicious(
            action: "Geo.Blocked",
            context: context,
            details: new SecurityEventDetails(
                Reason: "Request blocked by geo policy.",
                CountryCode: countryCode));
    }

    /// <summary>
    /// Remembers the networks (the IP as it is masked in the logs) and browsers each account used within
    /// <see cref="SecurityMonitoringOptions.IpChangeWindow"/>. A phone that hops between Wi-Fi and mobile
    /// data, or a carrier that hands out two addresses in turn, is not news: only a network and a browser
    /// both unseen for this account raise the warning. A known browser on a new network is kept as
    /// information. The first request after a restart only fills the memory.
    /// </summary>
    public void TrackIpChange(Guid userId, string ip)
    {
        if (string.IsNullOrWhiteSpace(ip))
        {
            return;
        }

        var context = BuildContext(ip);
        var network = MaskIp(ip)!;
        var device = ShortHash(context.UserAgent) ?? "unknown";
        var now = DateTimeOffset.UtcNow;
        var key = $"known-places:{userId}";
        (bool FirstSight, bool NewNetwork, bool NewDevice, string[] OtherNetworks) visit;

        lock (_cacheLock)
        {
            var places = _cache.Get<KnownPlacesModel>(key) ?? new KnownPlacesModel();
            visit = places.Visit(network, device, now, _options.IpChangeWindow);
            _cache.Set(key, places, new MemoryCacheEntryOptions { SlidingExpiration = _options.IpChangeWindow });
        }

        if (visit.FirstSight || !visit.NewNetwork)
        {
            return;
        }

        var details = new SecurityEventDetails(
            Email: context.Email,
            KnownNetworks: string.Join(", ", visit.OtherNetworks.Take(MaxShownNetworks)),
            Device: DeviceOf(context.UserAgent),
            NewDevice: visit.NewDevice);

        if (visit.NewDevice)
        {
            LogSuspicious("Auth.IpChanged", context, details with { Reason = "A new browser from a new network." });
        }
        else
        {
            LogSuspicious("Auth.NetworkAdded", context, details with { Reason = "A known browser from a new network." }, suspicious: false);
        }
    }

    private const int MaxShownNetworks = 4;

    private RequestContext BuildContext(string? ipOverride = null)
    {
        var httpContext = _httpContextAccessor.HttpContext;
        if (httpContext == null)
        {
            return new RequestContext(null, ipOverride, null, null, null, null, null, null, null, null, null);
        }

        var userId = httpContext.User.GetUserKeyValue();
        var email = httpContext.User.FindFirst(ClaimTypes.Email)?.Value ?? httpContext.User.FindFirst("email")?.Value;

        var ip = ipOverride ?? httpContext.Connection.RemoteIpAddress?.ToString();
        var path = SecretRules.Mask(httpContext.Request?.Path.Value);
        var method = httpContext.Request?.Method;
        var userAgent = httpContext.Request?.Headers["User-Agent"].ToString();
        var traceId = Activity.Current?.TraceId.ToString() ?? httpContext.TraceIdentifier;
        var requestId = httpContext.TraceIdentifier;
        var host = httpContext.Request?.Host.Value;
        var query = httpContext.Request?.QueryString.Value;
        // Behind Cloudflare the country is already on the request; no lookup is made for a log line.
        var country = httpContext.Request?.Headers["CF-IPCountry"].ToString();

        return new RequestContext(userId, ip, path, method, userAgent, traceId, requestId, host, query, country, email);
    }

    private void LogSuspicious(
        string action,
        RequestContext context,
        SecurityEventDetails details,
        bool suspicious = true)
    {
        using (LogContext.PushProperty("EventType", suspicious ? "Security.Suspicious" : "Security.Activity"))
        using (LogContext.PushProperty("Action", action))
        {
            var payload = new
            {
                Action = action,
                ActorUserId = context.UserId,
                Email = MaskEmail(details.Email),
                EmailHash = ShortHash(details.Email),
                Ip = MaskIp(context.Ip),
                KnownNetworks = details.KnownNetworks,
                Device = details.Device,
                NewDevice = details.NewDevice,
                UserAgentHash = ShortHash(context.UserAgent),
                Path = context.Path,
                Method = context.Method,
                TraceId = context.TraceId,
                RequestId = context.RequestId,
                PolicyName = details.PolicyName,
                CountryCode = details.CountryCode ?? UsableCountry(context.Country),
                Count = details.Count,
                Reason = details.Reason
            };

            if (suspicious)
            {
                LogSuspiciousEvent(_logger, action, payload);
            }
            else
            {
                LogSecurityActivity(_logger, action, payload);
            }
        }
    }

    private bool TryIncrementCounter(string key, int threshold, TimeSpan window, out int count)
    {
        lock (_cacheLock)
        {
            if (!_cache.TryGetValue(key, out CounterState? state))
            {
                state = new CounterState();
            }
            state ??= new CounterState();

            state.Count += 1;
            count = state.Count;

            var shouldNotify = state.Count >= threshold && !state.Notified;
            if (shouldNotify)
            {
                state.Notified = true;
            }

            _cache.Set(
                key,
                state,
                new MemoryCacheEntryOptions
                {
                    AbsoluteExpirationRelativeToNow = window
                });

            return shouldNotify;
        }
    }

    private static string BuildAttemptKey(string type, string email, string? ip)
    {
        var normalized = NormalizeEmail(email);
        var ipPart = string.IsNullOrWhiteSpace(ip) ? "unknown" : ip;
        return $"security:{type}:{normalized}:{ipPart}";
    }

    private static string NormalizeEmail(string email)
    {
        return email.Trim().ToLowerInvariant();
    }

    private sealed class CounterState
    {
        public int Count { get; set; }
        public bool Notified { get; set; }
    }

    private sealed record SecurityEventDetails(
        string? Email = null,
        int? Count = null,
        string? Reason = null,
        string? PolicyName = null,
        string? CountryCode = null,
        string? KnownNetworks = null,
        string? Device = null,
        bool? NewDevice = null);

    private sealed record RequestContext(
        string? UserId,
        string? Ip,
        string? Path,
        string? Method,
        string? UserAgent,
        string? TraceId,
        string? RequestId,
        string? Host,
        string? Query,
        string? Country,
        string? Email);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Security event: {Action}. {@Payload}")]
    private static partial void LogSuspiciousEvent(ILogger logger, string action, object payload);

    [LoggerMessage(Level = LogLevel.Information, Message = "Security event: {Action}. {@Payload}")]
    private static partial void LogSecurityActivity(ILogger logger, string action, object payload);

    [LoggerMessage(Level = LogLevel.Information, Message = "Audit action: {Action}. {@Payload}")]
    private static partial void LogAuditAction(ILogger logger, string action, object? payload);
}
