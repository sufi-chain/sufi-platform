using MongoDB.Bson;
using Shouldly;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Sprints;
using Xunit;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Sprints;

public class TicketSprintMongoMappingTests
{
    [Fact]
    public void Sprint_and_scope_documents_keep_typed_planning_fields()
    {
        var projectId = Guid.NewGuid();
        var sprint = new TicketSprint(
            Guid.NewGuid(),
            null,
            projectId,
            "Sprint 1",
            "Ship the backlog",
            new DateTime(2026, 12, 1, 0, 0, 0, DateTimeKind.Utc),
            new DateTime(2026, 12, 14, 0, 0, 0, DateTimeKind.Utc));
        var change = new TicketSprintScopeChange(
            Guid.NewGuid(),
            null,
            projectId,
            sprint.Id,
            Guid.NewGuid(),
            TicketSprintScopeChangeKind.Added,
            5.5m,
            90,
            new DateTime(2026, 12, 1, 8, 0, 0, DateTimeKind.Utc));

        var sprintDoc = sprint.ToBsonDocument();
        var changeDoc = change.ToBsonDocument();

        sprintDoc["ProjectId"].AsGuid.ShouldBe(projectId);
        sprintDoc["Name"].AsString.ShouldBe("Sprint 1");
        sprintDoc["State"].AsInt32.ShouldBe((int)TicketSprintState.Planned);
        changeDoc["SprintId"].AsGuid.ShouldBe(sprint.Id);
        changeDoc["Kind"].AsInt32.ShouldBe((int)TicketSprintScopeChangeKind.Added);
        changeDoc["StoryPointsAfter"].ToDecimal().ShouldBe(5.5m);
        changeDoc["OriginalEstimateMinutesAfter"].AsInt32.ShouldBe(90);
    }
}
