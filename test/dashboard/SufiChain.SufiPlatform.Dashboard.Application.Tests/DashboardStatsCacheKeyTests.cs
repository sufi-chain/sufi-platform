using Shouldly;
using SufiChain.SufiPlatform.Dashboard.Dashboard;
using Xunit;

namespace SufiChain.SufiPlatform.Dashboard;

public class DashboardStatsCacheKeyTests
{
    [Fact]
    public void Same_day_different_hour_is_a_different_cache_stamp()
    {
        var morning = new DateTime(2026, 12, 14, 8, 0, 0, DateTimeKind.Utc);
        var evening = new DateTime(2026, 12, 14, 18, 0, 0, DateTimeKind.Utc);

        DashboardStatsCacheKey.Hour(morning).ShouldBe("2026121408");
        DashboardStatsCacheKey.Hour(evening).ShouldBe("2026121418");
        DashboardStatsCacheKey.Hour(morning).ShouldNotBe(DashboardStatsCacheKey.Hour(evening));
    }
}
