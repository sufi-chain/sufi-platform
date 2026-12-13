using Shouldly;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Boards;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.IssueTypes;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Tickets;
using Xunit;

namespace SufiChain.SufiPlatform.HelpDesk.Tickets;

public class TicketBoardSwimlaneTests
{
    [Fact]
    public void Options_keep_the_board_lanes_and_add_epic_and_issue_type()
    {
        TicketBoardSwimlaneKeys.AllKeys.ShouldBe(
        [
            TicketBoardSwimlaneKeys.None,
            TicketBoardSwimlaneKeys.Assignee,
            TicketBoardSwimlaneKeys.Priority,
            TicketBoardSwimlaneKeys.Epic,
            TicketBoardSwimlaneKeys.IssueType
        ]);
    }

    [Fact]
    public void None_assignee_and_priority_are_separate_lanes()
    {
        var assigned = Card(assignee: Guid.NewGuid(), priority: TicketPriority.High);
        var open = Card(priority: TicketPriority.Low);
        var cards = new List<TicketSwimlaneCard> { assigned, open };

        var none = TicketBoardSwimlaneGrouper.Group(TicketBoardSwimlaneKeys.None, cards);
        none.Single().Key.ShouldBe(TicketBoardSwimlaneKeys.All);
        none.Single().TicketIds.Count.ShouldBe(2);

        var byAssignee = TicketBoardSwimlaneGrouper.Group(TicketBoardSwimlaneKeys.Assignee, cards);
        byAssignee.Single(lane => lane.Key == TicketBoardSwimlaneKeys.Unassigned).TicketIds.ShouldBe([open.TicketId]);
        byAssignee.Single(lane => lane.EntityId == assigned.AssigneeId).TicketIds.ShouldBe([assigned.TicketId]);
        byAssignee.Last().Key.ShouldBe(TicketBoardSwimlaneKeys.Unassigned);

        var byPriority = TicketBoardSwimlaneGrouper.Group(TicketBoardSwimlaneKeys.Priority, cards);
        byPriority.Select(lane => lane.Key).ShouldBe(["High", "Low"], ignoreOrder: true);
    }

    [Fact]
    public void Epic_lane_walks_story_and_subtask_and_leaves_orphans_together()
    {
        var epic = Card(level: TicketIssueTypeLevel.Epic);
        var story = Card(level: TicketIssueTypeLevel.Story, parentId: epic.TicketId);
        var task = Card(level: TicketIssueTypeLevel.Subtask, parentId: story.TicketId);
        var orphan = Card(level: TicketIssueTypeLevel.Story);
        var relatives = new Dictionary<Guid, TicketSwimlaneCard>
        {
            [epic.TicketId] = epic,
            [story.TicketId] = story
        };

        var lanes = TicketBoardSwimlaneGrouper.Group(
            TicketBoardSwimlaneKeys.Epic,
            [task, orphan],
            relatives);

        lanes.Single(lane => lane.EntityId == epic.TicketId).TicketIds.ShouldBe([task.TicketId]);
        lanes.Single(lane => lane.Key == TicketBoardSwimlaneKeys.NoEpic).TicketIds.ShouldBe([orphan.TicketId]);
        lanes.Last().Key.ShouldBe(TicketBoardSwimlaneKeys.NoEpic);
    }

    [Fact]
    public void An_epic_card_is_its_own_lane_and_a_cycle_does_not_loop()
    {
        var epic = Card(level: TicketIssueTypeLevel.Epic);
        var leftId = Guid.NewGuid();
        var rightId = Guid.NewGuid();
        var left = new TicketSwimlaneCard
        {
            TicketId = leftId,
            Level = TicketIssueTypeLevel.Story,
            ParentTicketId = rightId
        };
        var right = new TicketSwimlaneCard
        {
            TicketId = rightId,
            Level = TicketIssueTypeLevel.Story,
            ParentTicketId = leftId
        };

        var lanes = TicketBoardSwimlaneGrouper.Group(
            TicketBoardSwimlaneKeys.Epic,
            [epic, left],
            new Dictionary<Guid, TicketSwimlaneCard> { [right.TicketId] = right, [left.TicketId] = left });

        lanes.Single(lane => lane.EntityId == epic.TicketId).TicketIds.ShouldBe([epic.TicketId]);
        lanes.Single(lane => lane.Key == TicketBoardSwimlaneKeys.NoEpic).TicketIds.ShouldBe([left.TicketId]);
    }

    [Fact]
    public void Issue_type_lanes_group_by_type_and_keep_an_empty_type_last()
    {
        var bug = Guid.NewGuid();
        var story = Guid.NewGuid();
        var bugCard = Card(issueTypeId: bug);
        var storyCard = Card(issueTypeId: story);
        var plain = Card();

        var lanes = TicketBoardSwimlaneGrouper.Group(
            TicketBoardSwimlaneKeys.IssueType,
            [plain, bugCard, storyCard]);

        lanes.Single(lane => lane.EntityId == bug).TicketIds.ShouldBe([bugCard.TicketId]);
        lanes.Single(lane => lane.EntityId == story).TicketIds.ShouldBe([storyCard.TicketId]);
        lanes.Last().Key.ShouldBe(TicketBoardSwimlaneKeys.NoIssueType);
        lanes.Last().TicketIds.ShouldBe([plain.TicketId]);
    }

    [Fact]
    public void An_unknown_swimlane_is_refused()
    {
        Should.Throw<ArgumentOutOfRangeException>(() =>
            TicketBoardSwimlaneGrouper.Group("sprint", []));
    }

    private static TicketSwimlaneCard Card(
        Guid? issueTypeId = null,
        TicketIssueTypeLevel? level = null,
        Guid? parentId = null,
        Guid? assignee = null,
        TicketPriority priority = TicketPriority.Normal) =>
        new()
        {
            TicketId = Guid.NewGuid(),
            IssueTypeId = issueTypeId,
            Level = level,
            ParentTicketId = parentId,
            AssigneeId = assignee,
            Priority = priority
        };
}
