using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using ProjectK.Common.Options.IdentityModule;
using ProjectK.Infrastructure.Integrations.Logging;
using ProjectK.Infrastructure.Integrations.Logging.TelegramDevAlerts;
using Serilog;
using Serilog.Core;
using Serilog.Events;
using Serilog.Extensions.Logging;

namespace ProjectK.Infrastructure.Tests.Integrations.Logging;

/// <summary>
/// The «new network» warning: a phone hopping between two carriers is not news, a stranger's browser
/// on a network the account never used is.
/// </summary>
public class ActivityLogServiceIpTests
{
    private const string Phone = "Mozilla/5.0 (Linux; Android 14) AppleWebKit/537.36 Chrome/131.0 Mobile Safari/537.36";
    private const string Laptop = "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 Chrome/131.0 Safari/537.36 Edg/131.0";

    private static readonly Guid User = Guid.Parse("e29b0589-4404-4408-a5d4-f4dc39abe204");

    private sealed class Recorder : ILogger<ActivityLogService>
    {
        public List<(LogLevel Level, string Text)> Entries { get; } = [];
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;
        public bool IsEnabled(LogLevel logLevel) => true;
        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter) =>
            Entries.Add((logLevel, formatter(state, exception)));
    }

    private sealed class Capture : ILogEventSink
    {
        public List<LogEvent> Events { get; } = [];
        public void Emit(LogEvent logEvent) => Events.Add(logEvent);
    }

    private readonly Recorder _log = new();
    private readonly HttpContextAccessor _accessor = new();
    private readonly ActivityLogService _service;

    public ActivityLogServiceIpTests()
    {
        _service = new ActivityLogService(_log, _accessor, new MemoryCache(new MemoryCacheOptions()), Options.Create(new SecurityMonitoringOptions()));
    }

    private void Request(string ip, string userAgent) => Visit(_service, ip, userAgent);

    private void Visit(ActivityLogService service, string ip, string userAgent)
    {
        var context = new DefaultHttpContext
        {
            User = new ClaimsPrincipal(new ClaimsIdentity(
                [new Claim(ClaimTypes.NameIdentifier, User.ToString()), new Claim(ClaimTypes.Email, "roman@example.com")], "test"))
        };
        context.Request.Headers["User-Agent"] = userAgent;
        _accessor.HttpContext = context;
        service.TrackIpChange(User, ip);
    }

    private IEnumerable<string> Warnings => _log.Entries.Where(e => e.Level == LogLevel.Warning).Select(e => e.Text);

    [Fact]
    public void OneBrowser_SwitchingBetweenTwoNetworks_IsNotAWarning()
    {
        foreach (var ip in new[] { "176.121.10.1", "178.137.20.2", "176.121.10.1", "178.137.20.2", "176.121.10.3" })
        {
            Request(ip, Phone);
        }

        Assert.Empty(Warnings);
        var added = Assert.Single(_log.Entries);
        Assert.Equal(LogLevel.Information, added.Level);
        Assert.Contains("Auth.NetworkAdded", added.Text);
    }

    [Fact]
    public void ANewBrowser_FromANewNetwork_IsAWarning_ThatNamesTheDeviceAndTheKnownNetworks()
    {
        Request("176.121.10.1", Phone);
        Request("93.123.4.5", Laptop);

        var warning = Assert.Single(Warnings);
        Assert.Contains("Auth.IpChanged", warning);
        Assert.Contains("Edge · Windows", warning);
        Assert.Contains("176.121.x.x", warning);
        Assert.Contains("r***n@example.com", warning);
    }

    /// <summary>
    /// The whole way the alert goes: the service, the Serilog bridge the API runs, the message. The
    /// payload must arrive as a structure, or the chat reads «анонім» with no address.
    /// </summary>
    [Fact]
    public void TheAlert_NamesTheAccountTheNetworkAndTheDevice()
    {
        var capture = new Capture();
        using var serilog = new LoggerConfiguration().MinimumLevel.Verbose().Enrich.FromLogContext().WriteTo.Sink(capture).CreateLogger();
        using var bridge = new SerilogLoggerFactory(serilog);
        var service = new ActivityLogService(
            bridge.CreateLogger<ActivityLogService>(), _accessor, new MemoryCache(new MemoryCacheOptions()), Options.Create(new SecurityMonitoringOptions()));

        Visit(service, "176.121.10.1", Phone);
        Visit(service, "178.137.20.2", Phone);
        Visit(service, "93.123.4.5", Laptop);

        Assert.Equal([LogEventLevel.Information, LogEventLevel.Warning], capture.Events.Select(e => e.Level));
        Assert.All(capture.Events, e => Assert.IsType<StructureValue>(e.Properties["Payload"]));

        var alert = TelegramAlertRules.Describe(capture.Events[1], "Production", "1.5", null);
        Assert.Equal($"sec|Auth.IpChanged|{User}", alert.GroupKey);
        Assert.Contains($"<code>{User}</code>", alert.Text);
        Assert.Contains("93.123.x.x", alert.Text);
        Assert.Contains("Edge · Windows (новий)", alert.Text);
        Assert.Contains("176.121.x.x", alert.Text);
        Assert.DoesNotContain("анонім", alert.Text);
        Assert.DoesNotContain("example.com", alert.Text);
    }

    [Fact]
    public void ANewBrowser_OnAKnownNetwork_IsNotAWarning()
    {
        Request("176.121.10.1", Phone);
        Request("176.121.10.1", Laptop);

        Assert.Empty(_log.Entries);
    }

    [Fact]
    public void TheFirstRequestAfterARestart_OnlyFillsTheMemory()
    {
        Request("93.123.4.5", Laptop);

        Assert.Empty(_log.Entries);
    }
}
