using System.Globalization;
using System.Security.Cryptography;
using System.Text;

namespace ProjectK.Infrastructure.Integrations.Logging;

/// <summary>How a log line keeps a person out of it: masked email and IP, short hashes, a device in two words.</summary>
internal static class ActivityLogRules
{
    public static string? MaskEmail(string? email)
    {
        if (string.IsNullOrWhiteSpace(email) || !email.Contains('@', StringComparison.Ordinal))
        {
            return null;
        }

        var parts = email.Split('@', 2, StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length != 2)
        {
            return null;
        }

        var local = parts[0];
        var domain = parts[1];
        if (local.Length <= 2)
        {
            return $"{new string('*', local.Length)}@{domain}";
        }

        var maskedLocal = $"{local[0]}{new string('*', local.Length - 2)}{local[^1]}";
        return $"{maskedLocal}@{domain}";
    }

    public static string? MaskIp(string? ip)
    {
        if (string.IsNullOrWhiteSpace(ip))
        {
            return null;
        }

        if (ip.Contains('.', StringComparison.Ordinal))
        {
            var segments = ip.Split('.');
            if (segments.Length == 4)
            {
                return $"{segments[0]}.{segments[1]}.x.x";
            }
            return "x.x.x.x";
        }

        if (ip.Contains(':', StringComparison.Ordinal))
        {
            var segments = ip.Split(':', StringSplitOptions.RemoveEmptyEntries);
            if (segments.Length >= 3)
            {
                return $"{segments[0]}:{segments[1]}:{segments[2]}:x:x:x:x";
            }
            return "x:x:x:x";
        }

        return "x.x.x.x";
    }

    public const int MaxUserAgentLength = 160;
    public const int MaxQueryLength = 200;

    public static string? Shorten(string? value, int maxLength)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        return value.Length <= maxLength ? value : string.Concat(value.AsSpan(0, maxLength), "…");
    }

    /// <summary>Cloudflare's two-letter code; «XX» (unknown) and «T1» (Tor) say nothing of a country.</summary>
    public static string? UsableCountry(string? code) =>
        string.IsNullOrWhiteSpace(code) || code.Length != 2 || code is "XX" or "T1" ? null : code.ToUpperInvariant();

    public static string? ShortHash(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        var bytes = Encoding.UTF8.GetBytes(value);
        var hash = SHA256.HashData(bytes);
        var builder = new StringBuilder(12);
        for (var i = 0; i < 6; i++)
        {
            builder.Append(hash[i].ToString("x2", CultureInfo.InvariantCulture));
        }
        return builder.ToString();
    }

    /// <summary>«Chrome · Android»: enough for a person to tell their phone from a stranger's laptop.</summary>
    public static string? DeviceOf(string? userAgent)
    {
        if (string.IsNullOrWhiteSpace(userAgent))
        {
            return null;
        }

        string? browser = userAgent switch
        {
            _ when userAgent.Contains("Edg/", StringComparison.Ordinal) => "Edge",
            _ when userAgent.Contains("OPR/", StringComparison.Ordinal) => "Opera",
            _ when userAgent.Contains("SamsungBrowser/", StringComparison.Ordinal) => "Samsung Internet",
            _ when userAgent.Contains("Firefox/", StringComparison.Ordinal) || userAgent.Contains("FxiOS/", StringComparison.Ordinal) => "Firefox",
            _ when userAgent.Contains("Chrome/", StringComparison.Ordinal) || userAgent.Contains("CriOS/", StringComparison.Ordinal) => "Chrome",
            _ when userAgent.Contains("Safari/", StringComparison.Ordinal) => "Safari",
            _ => null
        };
        string? system = userAgent switch
        {
            _ when userAgent.Contains("Android", StringComparison.Ordinal) => "Android",
            _ when userAgent.Contains("iPhone", StringComparison.Ordinal) || userAgent.Contains("iPad", StringComparison.Ordinal) => "iOS",
            _ when userAgent.Contains("Windows", StringComparison.Ordinal) => "Windows",
            _ when userAgent.Contains("Mac OS X", StringComparison.Ordinal) => "macOS",
            _ when userAgent.Contains("Linux", StringComparison.Ordinal) => "Linux",
            _ => null
        };

        return browser is null && system is null
            ? Shorten(userAgent, 60)
            : string.Join(" · ", new[] { browser, system }.Where(part => part is not null));
    }
}
