using System.Globalization;

namespace SufiChain.SufiPlatform.Identity;

/// <summary>
/// The dashboard identity counts and the Security Logs page share one UTC window.
/// The link carries that window, and the page uses those instants instead of its 7-day default.
/// </summary>
public static class SecurityLogListWindow
{
    public const string PagePath = "/panel/admin/identity/security-logs";

    public static string ToPath(DateTime fromUtc, DateTime toUtc)
    {
        var from = Normalize(fromUtc);
        var to = Normalize(toUtc);
        return $"{PagePath}?start={Escape(from)}&end={Escape(to)}";
    }

    public static bool TryParse(string? start, string? end, out DateTime fromUtc, out DateTime toUtc)
    {
        fromUtc = default;
        toUtc = default;
        if (!TryInstant(start, out fromUtc) || !TryInstant(end, out toUtc) || toUtc < fromUtc)
        {
            return false;
        }

        return true;
    }

    public static DateTime Normalize(DateTime value)
    {
        var utc = value.Kind == DateTimeKind.Unspecified
            ? DateTime.SpecifyKind(value, DateTimeKind.Utc)
            : value.ToUniversalTime();
        return new DateTime(utc.Year, utc.Month, utc.Day, utc.Hour, utc.Minute, utc.Second, DateTimeKind.Utc);
    }

    private static string Escape(DateTime utc) =>
        Uri.EscapeDataString(utc.ToString("yyyy-MM-ddTHH:mm:ssZ", CultureInfo.InvariantCulture));

    private static bool TryInstant(string? value, out DateTime utc)
    {
        utc = default;
        if (string.IsNullOrWhiteSpace(value))
        {
            return false;
        }

        if (!DateTime.TryParse(
                value,
                CultureInfo.InvariantCulture,
                DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal,
                out var parsed))
        {
            return false;
        }

        utc = Normalize(parsed);
        return true;
    }
}
