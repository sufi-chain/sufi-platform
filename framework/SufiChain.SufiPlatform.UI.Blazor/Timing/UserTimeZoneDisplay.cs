using System.Globalization;
using Microsoft.Extensions.DependencyInjection;
using SufiChain.SufiPlatform.Calendar;
using SufiChain.SufiPlatform.Settings;
using Volo.Abp.Settings;

namespace SufiChain.SufiPlatform.UI.Blazor.Timing;

/// <summary>
/// Display conversion for chat, tickets, and the operator console.
/// Zone ids go through <see cref="CalendarTimeZoneResolver"/> so IANA and Windows ids share one lookup
/// and this type does not keep its own offset table.
/// </summary>
public class UserTimeZoneDisplay : IUserTimeZoneDisplay
{
    /// <summary>
    /// Used when <see cref="TimingSettingNames.TimeZone"/> is missing.
    /// Tehran is UTC+3:30. A server in UTC or UTC+3 must not decide the clock.
    /// </summary>
    public const string DefaultTimeZoneId = "Asia/Tehran";

    /// <summary>
    /// The settings screen stores this word when the operator picks the default row.
    /// It is not a zone id.
    /// </summary>
    public const string UnspecifiedTimeZone = "Unspecified";

    private readonly ISettingProvider _settingProvider;

    public UserTimeZoneDisplay(ISettingProvider settingProvider)
    {
        _settingProvider = settingProvider;
    }

    public static TimeZoneInfo DefaultZone => Resolve(null);

    public async Task<TimeZoneInfo> GetAsync()
    {
        try
        {
            // ABP walks user, then tenant, then host/global for this setting.
            return Resolve(await _settingProvider.GetOrNullAsync(TimingSettingNames.TimeZone));
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            return DefaultZone;
        }
    }

    /// <summary>
    /// Resolves a configured id. Null, blank, and <see cref="UnspecifiedTimeZone"/> mean Tehran.
    /// An id the host cannot find also falls back to Tehran, never to <see cref="TimeZoneInfo.Local"/>.
    /// </summary>
    public static TimeZoneInfo Resolve(string? configuredId)
    {
        var id = Normalize(configuredId);
        return CalendarTimeZoneResolver.TryFind(id)
            ?? CalendarTimeZoneResolver.TryFind(DefaultTimeZoneId)
            ?? TimeZoneInfo.Utc;
    }

    /// <summary>
    /// Converts a persisted instant to wall time in <paramref name="zone"/>.
    /// Unspecified values are UTC, which is how SQL stores them. This does not call <see cref="DateTime.ToLocalTime"/>.
    /// </summary>
    public static DateTime ToDisplayTime(DateTime value, TimeZoneInfo zone)
    {
        var utc = value.Kind switch
        {
            DateTimeKind.Utc => value,
            DateTimeKind.Local => value.ToUniversalTime(),
            _ => DateTime.SpecifyKind(value, DateTimeKind.Utc)
        };

        return TimeZoneInfo.ConvertTimeFromUtc(utc, zone);
    }

    /// <summary>
    /// The last millisecond of <paramref name="day"/> in <paramref name="zone"/>, stored as UTC.
    /// A picked date stays valid through that local day. V99 (short-link expiry) uses the same instant.
    /// </summary>
    public static DateTime EndOfLocalDayAsUtc(DateOnly day, TimeZoneInfo zone)
    {
        var local = DateTime.SpecifyKind(day.ToDateTime(new TimeOnly(23, 59, 59, 999)), DateTimeKind.Unspecified);
        return DateTime.SpecifyKind(TimeZoneInfo.ConvertTimeToUtc(local, zone), DateTimeKind.Utc);
    }

    /// <summary>The calendar day of a stored instant in <paramref name="zone"/>.</summary>
    public static DateOnly LocalDate(DateTime value, TimeZoneInfo zone) =>
        DateOnly.FromDateTime(ToDisplayTime(value, zone));

    public static string Format(DateTime value, string format, TimeZoneInfo zone, CultureInfo? culture = null)
    {
        var display = ToDisplayTime(value, zone);
        return culture == null ? display.ToString(format) : display.ToString(format, culture);
    }

    public static string FormatWithZone(DateTime value, string format, TimeZoneInfo zone, CultureInfo? culture = null)
    {
        return $"{Format(value, format, zone, culture)} ({ShortLabel(zone)})";
    }

    /// <summary>Short clock label, for example TT for Asia/Tehran.</summary>
    public static string ShortLabel(TimeZoneInfo zone)
    {
        var id = zone.Id;
        if (id.Equals("Asia/Tehran", StringComparison.OrdinalIgnoreCase)
            || id.Equals("Iran Standard Time", StringComparison.OrdinalIgnoreCase))
        {
            return "TT";
        }

        var slash = id.LastIndexOf('/');
        var leaf = slash >= 0 ? id[(slash + 1)..] : id;
        return leaf.Length <= 3 ? leaf.ToUpperInvariant() : leaf[..2].ToUpperInvariant();
    }

    /// <summary>
    /// The calendar date of <paramref name="utcNow"/> in <paramref name="zone"/>.
    /// </summary>
    public static DateOnly Today(DateTime utcNow, TimeZoneInfo zone) =>
        DateOnly.FromDateTime(ToDisplayTime(utcNow, zone).Date);

    /// <summary>
    /// Start of a wall-clock day, as UTC, for a query bound.
    /// </summary>
    public static DateTime WallStartToUtc(DateOnly day, TimeZoneInfo zone) =>
        TimeZoneInfo.ConvertTimeToUtc(
            DateTime.SpecifyKind(day.ToDateTime(TimeOnly.MinValue), DateTimeKind.Unspecified),
            zone);

    /// <summary>
    /// End of a wall-clock day, as UTC, for a query bound.
    /// </summary>
    public static DateTime WallEndToUtc(DateOnly day, TimeZoneInfo zone) =>
        TimeZoneInfo.ConvertTimeToUtc(
            DateTime.SpecifyKind(day.ToDateTime(TimeOnly.MaxValue), DateTimeKind.Unspecified),
            zone);

    public static async Task<TimeZoneInfo> LoadAsync(IServiceProvider services)
    {
        var display = services.GetService<IUserTimeZoneDisplay>();
        if (display == null)
        {
            return DefaultZone;
        }

        return await display.GetAsync();
    }

    private static string? Normalize(string? configuredId)
    {
        if (string.IsNullOrWhiteSpace(configuredId))
        {
            return null;
        }

        var trimmed = configuredId.Trim();
        return trimmed.Equals(UnspecifiedTimeZone, StringComparison.OrdinalIgnoreCase) ? null : trimmed;
    }
}
