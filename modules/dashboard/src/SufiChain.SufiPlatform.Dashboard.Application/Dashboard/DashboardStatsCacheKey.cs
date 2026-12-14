using System.Globalization;

namespace SufiChain.SufiPlatform.Dashboard.Dashboard;

/// <summary>
/// Dashboard cache stamps include the hour so a same-day refresh does not reuse yesterday's hour.
/// </summary>
public static class DashboardStatsCacheKey
{
    public static string Hour(DateTime value)
    {
        var utc = value.Kind == DateTimeKind.Utc ? value : value.ToUniversalTime();
        return utc.ToString("yyyyMMddHH", CultureInfo.InvariantCulture);
    }
}
