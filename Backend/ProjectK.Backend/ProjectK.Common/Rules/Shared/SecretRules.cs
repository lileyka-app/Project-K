using System.Security.Cryptography;
using System.Text;

namespace ProjectK.Common.Rules.Shared;

/// <summary>
/// Secrets the backend hides, stores and checks.
/// <para>
/// Paths whose tail is a secret. The calendar link carries its token in the path, because a calendar
/// app sends nothing else, and so does a shared member card; every place that writes a request path
/// down — the request log, the scope of every log line inside the request, the activity record,
/// telemetry — cuts it here first.
/// </para>
/// <para>
/// One-way digest of a high-entropy secret (a random token, not a password), so the row can be found
/// by it without keeping the secret itself.
/// </para>
/// <para>
/// Compares a caller-supplied secret with the configured one in constant time, so the answer takes
/// as long for a wrong first byte as for a wrong last one. Used wherever a header or body field is
/// checked against a shared key: the rate-limit bypass, the load-test login, the e2e reset token.
/// </para>
/// </summary>
public static class SecretRules
{
    public const string CalendarFeedRoute = "api/calendar/feed";
    public const string PublicCardRoute = "api/public/card";
    public const string CalendarFeedPrefix = "/" + CalendarFeedRoute + "/";
    public const string PublicCardPrefix = "/" + PublicCardRoute + "/";
    private const string Masked = "***";

    private static readonly string[] Prefixes = [CalendarFeedPrefix, PublicCardPrefix];

    public static bool IsSecret(string? path) => PrefixOf(path) is not null;

    public static string? Mask(string? path) => PrefixOf(path) is { } prefix ? prefix + Masked : path;

    /// <summary>The same for a full URL (telemetry keeps the whole of it).</summary>
    public static string? MaskUrl(string? url)
    {
        if (url is null)
        {
            return null;
        }

        foreach (var prefix in Prefixes)
        {
            var at = url.IndexOf(prefix, StringComparison.OrdinalIgnoreCase);
            if (at >= 0)
            {
                return url[..(at + prefix.Length)] + Masked;
            }
        }

        return url;
    }

    private static string? PrefixOf(string? path) =>
        path is null ? null : Prefixes.FirstOrDefault(p => path.StartsWith(p, StringComparison.OrdinalIgnoreCase));

    public static string Sha256Hex(string secret) =>
        Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(secret)));

    /// <summary>A fresh random token, URL-safe base64 without padding.</summary>
    public static string NewToken(int bytes = 32)
    {
        var buffer = RandomNumberGenerator.GetBytes(bytes);
        return Convert.ToBase64String(buffer).TrimEnd('=').Replace('+', '-').Replace('/', '_');
    }

    public static bool Matches(string? provided, string? expected)
    {
        if (string.IsNullOrEmpty(provided) || string.IsNullOrEmpty(expected))
        {
            return false;
        }

        return CryptographicOperations.FixedTimeEquals(
            Encoding.UTF8.GetBytes(provided),
            Encoding.UTF8.GetBytes(expected));
    }
}
