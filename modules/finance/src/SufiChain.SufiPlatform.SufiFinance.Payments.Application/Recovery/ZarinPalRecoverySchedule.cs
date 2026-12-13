using System.Globalization;

namespace SufiChain.SufiPlatform.SufiFinance.Payments;

public static class ZarinPalRecoverySchedule
{
    public const string TehranTimeZoneId = "Asia/Tehran";
    public const string WindowsTehranTimeZoneId = "Iran Standard Time";
    public const string InquiryCacheKey = "SufiFinance:ZarinPalRecovery:LastInquiry";
    public const string ReconciliationCacheKeyPrefix = "SufiFinance:ZarinPalRecovery:Reconciled:";

    public static TimeZoneInfo Tehran()
    {
        try
        {
            return TimeZoneInfo.FindSystemTimeZoneById(TehranTimeZoneId);
        }
        catch (TimeZoneNotFoundException)
        {
            return TimeZoneInfo.FindSystemTimeZoneById(WindowsTehranTimeZoneId);
        }
    }

    public static DateTime AsUtc(DateTime value)
    {
        return value.Kind switch
        {
            DateTimeKind.Utc => value,
            DateTimeKind.Local => value.ToUniversalTime(),
            _ => DateTime.SpecifyKind(value, DateTimeKind.Utc)
        };
    }

    public static DateTime ToTehran(DateTime utc)
    {
        return TimeZoneInfo.ConvertTimeFromUtc(AsUtc(utc), Tehran());
    }

    public static string TehranDay(DateTime utc) => ToTehran(utc).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    public static string PreviousTehranDay(DateTime utc)
    {
        return ToTehran(utc).Date.AddDays(-1).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
    }

    public static bool IsReconciliationDue(DateTime utcNow, int hour, string reportDay)
    {
        var local = ToTehran(utcNow);
        if (local.Hour < hour)
        {
            return false;
        }

        return string.Equals(PreviousTehranDay(utcNow), reportDay, StringComparison.Ordinal);
    }

    public static (DateTimeOffset From, DateTimeOffset To) DayWindow(string reportDay)
    {
        var day = DateTime.ParseExact(reportDay, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None);
        var zone = Tehran();
        var start = new DateTime(day.Year, day.Month, day.Day, 0, 0, 0, DateTimeKind.Unspecified);
        var end = start.AddDays(1);
        return (
            new DateTimeOffset(start, zone.GetUtcOffset(start)),
            new DateTimeOffset(end, zone.GetUtcOffset(end)));
    }

    public static TimeSpan UntilNextReconciliation(DateTime utcNow, int hour, int checkPeriodMinutes)
    {
        var zone = Tehran();
        var local = ToTehran(utcNow);
        var nextLocal = local.Hour < hour
            ? local.Date.AddHours(hour)
            : local.Date.AddDays(1).AddHours(hour);
        var nextUtc = TimeZoneInfo.ConvertTimeToUtc(DateTime.SpecifyKind(nextLocal, DateTimeKind.Unspecified), zone);
        var wait = nextUtc - AsUtc(utcNow);
        var floor = TimeSpan.FromMinutes(checkPeriodMinutes);
        return wait < floor ? floor : wait;
    }
}
