using System.Globalization;
using Shouldly;
using SufiChain.SufiPlatform.HelpDesk.LiveChat.Blazor;
using SufiChain.SufiPlatform.HelpDesk.Ticketing;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Blazor.Timing;
using SufiChain.SufiPlatform.UI.Blazor.Timing;
using Xunit;

namespace SufiChain.SufiPlatform.HelpDesk.Blazor.Tests;

public class TicketDisplayTimeTests
{
    private static readonly DateTime Utc = new(2026, 10, 30, 17, 55, 0, DateTimeKind.Utc);

    [Fact]
    public void CreationTime_17_55Z_displays_as_21_25_in_Tehran()
    {
        WithInvariantCulture(() =>
        {
            var zone = UserTimeZoneDisplay.Resolve("Asia/Tehran");
            TicketDisplayTime.Format(Utc, zone).ShouldBe("2026-10-30 21:25");
            new TicketClockProbe(zone).Show(Utc).ShouldBe("2026-10-30 21:25");
            TicketDisplayTime.FormatWithZone(Utc, zone).ShouldBe("2026-10-30 21:25 (Asia/Tehran)");
        });
    }

    [Fact]
    public void CreationTime_does_not_use_a_plus_three_offset()
    {
        WithInvariantCulture(() =>
        {
            var tehran = TicketDisplayTime.Format(Utc, UserTimeZoneDisplay.Resolve("Asia/Tehran"));
            var plus3 = TimeZoneInfo.CreateCustomTimeZone("UTC+3", TimeSpan.FromHours(3), "UTC+3", "UTC+3");
            tehran.ShouldBe("2026-10-30 21:25");
            TicketDisplayTime.Format(Utc, plus3).ShouldBe("2026-10-30 20:55");
            tehran.ShouldNotBe("2026-10-30 20:55");
            tehran.ShouldNotBe("2026-10-30 17:55");
        });
    }

    [Fact]
    public void Unset_zone_matches_Tehran()
    {
        WithInvariantCulture(() =>
            TicketDisplayTime.Format(Utc, UserTimeZoneDisplay.Resolve(null)).ShouldBe("2026-10-30 21:25"));
    }

    [Fact]
    public void Sentinel_sla_dates_render_as_a_dash()
    {
        WithInvariantCulture(() =>
        {
            var zone = UserTimeZoneDisplay.Resolve("Asia/Tehran");
            TicketDisplayTime.Format(null, zone).ShouldBe("\u2014");
            TicketDisplayTime.Format(DateTime.MaxValue, zone).ShouldBe("\u2014");
            TicketDisplayTime.Format(new DateTime(9000, 1, 1, 0, 0, 0, DateTimeKind.Utc), zone).ShouldBe("\u2014");
            TicketDisplayTime.Format(Utc, zone).ShouldBe("2026-10-30 21:25");
        });
    }

    [Fact]
    public void Operator_queue_and_timeline_times_use_Tehran()
    {
        var probe = new OperatorClockProbe(UserTimeZoneDisplay.Resolve(null));
        probe.Show(Utc).ShouldBe("21:25");
        probe.Show(Utc).ShouldNotBe("20:55");
        probe.Show(Utc).ShouldNotBe("17:55");
    }

    private static void WithInvariantCulture(Action assert)
    {
        var previous = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
            assert();
        }
        finally
        {
            CultureInfo.CurrentCulture = previous;
        }
    }

    private sealed class TicketClockProbe : TicketingComponentBase
    {
        public TicketClockProbe(TimeZoneInfo zone) => UseDisplayZone(zone);

        public string Show(DateTime value) => FormatDisplayTime(value);
    }

    private sealed class OperatorClockProbe : LiveChatComponentBase
    {
        public OperatorClockProbe(TimeZoneInfo zone) => UseDisplayZone(zone);

        public string Show(DateTime value) => FormatDisplayTime(value, "HH:mm");
    }
}
