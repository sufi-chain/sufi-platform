using Shouldly;
using Xunit;

namespace SufiChain.SufiPlatform.Identity;

public class SecurityLogListWindowTests
{
    [Fact]
    public void Dashboard_link_round_trips_the_same_security_log_window()
    {
        var from = new DateTime(2026, 12, 7, 8, 15, 0, DateTimeKind.Utc);
        var to = new DateTime(2026, 12, 14, 18, 45, 30, DateTimeKind.Utc);

        var path = SecurityLogListWindow.ToPath(from, to);
        var query = path.Split('?', 2)[1];
        var pairs = query.Split('&').Select(part => part.Split('=', 2)).ToDictionary(part => part[0], part => Uri.UnescapeDataString(part[1]));

        SecurityLogListWindow.TryParse(pairs["start"], pairs["end"], out var parsedFrom, out var parsedTo).ShouldBeTrue();
        parsedFrom.ShouldBe(from);
        parsedTo.ShouldBe(to);
        path.ShouldStartWith("/panel/admin/identity/security-logs?");
    }
}
