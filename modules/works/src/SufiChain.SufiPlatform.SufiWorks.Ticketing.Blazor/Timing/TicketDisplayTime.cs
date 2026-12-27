using SufiChain.SufiPlatform.UI.Blazor.Timing;

namespace SufiChain.SufiPlatform.SufiWorks.Ticketing.Blazor.Timing;

/// <summary>
/// Ticket and SLA timestamps shown to agents and requesters.
/// Sentinel due dates stay a dash. Real instants convert from UTC with <see cref="UserTimeZoneDisplay"/>.
/// </summary>
public static class TicketDisplayTime
{
    public const string Empty = "\u2014";

    public const string Pattern = "yyyy-MM-dd HH:mm";

    public static string Format(DateTime? value, TimeZoneInfo zone)
    {
        if (!value.HasValue || IsSentinelDueDate(value.Value))
        {
            return Empty;
        }

        return Format(value.Value, zone);
    }

    public static string Format(DateTime value, TimeZoneInfo zone) =>
        IsSentinelDueDate(value) ? Empty : UserTimeZoneDisplay.Format(value, Pattern, zone);

    public static string FormatWithZone(DateTime value, TimeZoneInfo zone) =>
        IsSentinelDueDate(value) ? Empty : UserTimeZoneDisplay.FormatWithZone(value, Pattern, zone);

    /// <summary>
    /// Calendar SLA returns <see cref="DateTime.MaxValue"/> when working hours are missing.
    /// Under fa-IR that renders as Persian year ~9378 and looks like a real due date.
    /// </summary>
    public static bool IsSentinelDueDate(DateTime value) =>
        value >= DateTime.MaxValue.AddDays(-1) || value.Year >= 9000;
}
