using Shouldly;
using SufiChain.SufiPlatform.SufiWorks.Ticketing;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Versions;
using Volo.Abp;
using Xunit;

namespace SufiChain.SufiPlatform.SufiWorks.Tickets;

public class TicketRoadmapPlannerTests
{
    [Fact]
    public void Roadmap_orders_dated_versions_first_and_stays_read_only()
    {
        var later = Guid.NewGuid();
        var earlier = Guid.NewGuid();
        var undated = Guid.NewGuid();
        var events = TicketRoadmapPlanner.Build(
        [
            new RoadmapVersionInput(later, "Later", null, new DateTime(2026, 6, 2, 0, 0, 0, DateTimeKind.Utc), null, TicketVersionState.Unreleased, 1, 2),
            new RoadmapVersionInput(undated, "Backlog", null, null, null, TicketVersionState.Unreleased, 0, 0),
            new RoadmapVersionInput(earlier, "Earlier", null, new DateTime(2026, 6, 1, 0, 0, 0, DateTimeKind.Utc), null, TicketVersionState.Released, 9, 4)
        ]);

        events.Select(item => item.VersionId).ShouldBe([earlier, later, undated]);
        events.ShouldAllBe(item => item.ReadOnly);
        events.ShouldAllBe(item => item.CalendarUrl == TicketingConsts.CalendarModuleUrl);
        events.ShouldAllBe(item => item.SourceType == TicketingConsts.VersionCalendarSourceType);
        events[0].SourceId.ShouldBe(earlier.ToString("D"));
    }

    [Fact]
    public void Release_fills_a_missing_date_and_reopen_clears_the_release_stamp()
    {
        var projectId = Guid.NewGuid();
        var version = new TicketVersion(Guid.NewGuid(), null, projectId, "1.0", null, null, 0);
        var releasedAt = new DateTime(2026, 12, 3, 15, 0, 0, DateTimeKind.Utc);
        version.Release(releasedAt);
        version.State.ShouldBe(TicketVersionState.Released);
        version.ReleasedAt.ShouldBe(releasedAt);
        version.ReleaseDate.ShouldBe(new DateTime(2026, 12, 3, 0, 0, 0, DateTimeKind.Utc));

        version.Reopen();
        version.State.ShouldBe(TicketVersionState.Unreleased);
        version.ReleasedAt.ShouldBeNull();

        Should.Throw<BusinessException>(() => new TicketVersion(Guid.NewGuid(), null, Guid.Empty, "x", null, null, 0))
            .Code.ShouldBe(TicketingErrorCodes.VersionProjectRequired);
    }
}
