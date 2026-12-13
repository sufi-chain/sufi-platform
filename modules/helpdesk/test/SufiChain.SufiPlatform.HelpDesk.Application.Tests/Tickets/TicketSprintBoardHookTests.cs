using Shouldly;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Boards;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Sprints;
using Xunit;

namespace SufiChain.SufiPlatform.HelpDesk.Tickets;

public class TicketSprintBoardHookTests
{
    private readonly TicketSprintBoardHook _hook = new();

    [Fact]
    public void Scrum_board_defaults_to_the_active_sprint_and_hides_other_cards()
    {
        var active = Sprint("Now", TicketSprintState.Active);
        var planned = Sprint("Next", TicketSprintState.Planned);
        var scope = _hook.Resolve(Request(TicketBoardKind.Scrum, null, active, planned));

        scope.Applies.ShouldBeTrue();
        scope.Backlog.ShouldBeFalse();
        scope.SprintId.ShouldBe(active.Id);
        scope.Name.ShouldBe("Now");
        scope.Goal.ShouldBe("Now goal");
        scope.StartOn.ShouldBe(active.StartOn);
        scope.EndOn.ShouldBe(active.EndOn);
        scope.CanComplete.ShouldBeTrue();
        scope.CanStart.ShouldBeFalse();
        scope.Selection.ShouldBe(active.Id.ToString("D"));
        scope.Options.Select(option => option.Key).ShouldBe(new[]
        {
            TicketSprintBoardSelection.Backlog,
            active.Id.ToString("D"),
            planned.Id.ToString("D")
        });
        scope.Includes(active.Id).ShouldBeTrue();
        scope.Includes(planned.Id).ShouldBeFalse();
        scope.Includes(null).ShouldBeFalse();
    }

    [Fact]
    public void Choosing_another_sprint_or_the_backlog_changes_the_filter()
    {
        var active = Sprint("Now", TicketSprintState.Active);
        var planned = Sprint("Next", TicketSprintState.Planned);
        var plannedScope = _hook.Resolve(Request(TicketBoardKind.Scrum, planned.Id.ToString("D"), active, planned));
        plannedScope.SprintId.ShouldBe(planned.Id);
        plannedScope.CanStart.ShouldBeTrue();
        plannedScope.CanComplete.ShouldBeFalse();
        plannedScope.Includes(planned.Id).ShouldBeTrue();
        plannedScope.Includes(active.Id).ShouldBeFalse();

        var backlog = _hook.Resolve(Request(TicketBoardKind.Scrum, TicketSprintBoardSelection.Backlog, active, planned));
        backlog.Backlog.ShouldBeTrue();
        backlog.SprintId.ShouldBeNull();
        backlog.Includes(null).ShouldBeTrue();
        backlog.Includes(Guid.Empty).ShouldBeTrue();
        backlog.Includes(active.Id).ShouldBeFalse();
        backlog.CanStart.ShouldBeFalse();
        backlog.CanComplete.ShouldBeFalse();
    }

    [Fact]
    public void A_missing_sprint_falls_back_to_the_active_one_and_an_empty_project_opens_the_backlog()
    {
        var active = Sprint("Now", TicketSprintState.Active);
        var missing = _hook.Resolve(Request(TicketBoardKind.Scrum, Guid.NewGuid().ToString("D"), active));
        missing.SprintId.ShouldBe(active.Id);

        var none = _hook.Resolve(Request(TicketBoardKind.Scrum, null));
        none.Applies.ShouldBeTrue();
        none.Backlog.ShouldBeTrue();
        none.Includes(null).ShouldBeTrue();
        none.Includes(Guid.NewGuid()).ShouldBeFalse();
        none.Options.Select(option => option.Key).ShouldBe(new[] { TicketSprintBoardSelection.Backlog });
    }

    [Fact]
    public void Kanban_boards_keep_every_card()
    {
        var active = Sprint("Now", TicketSprintState.Active);
        var scope = _hook.Resolve(Request(TicketBoardKind.Kanban, TicketSprintBoardSelection.Backlog, active));

        scope.Applies.ShouldBeFalse();
        scope.Includes(active.Id).ShouldBeTrue();
        scope.Includes(null).ShouldBeTrue();
        scope.Includes(Guid.NewGuid()).ShouldBeTrue();
    }

    [Fact]
    public void Progress_uses_story_points_and_ignores_cancelled_work()
    {
        var active = Sprint("Now", TicketSprintState.Active);
        var cards = new List<TicketSprintBoardCard>
        {
            new() { SprintId = active.Id, StoryPoints = 5m, IsDone = true },
            new() { SprintId = active.Id, StoryPoints = 5m, IsDone = false },
            new() { SprintId = active.Id, StoryPoints = 100m, IsCancelled = true, IsDone = false },
            new() { SprintId = Guid.NewGuid(), StoryPoints = 8m, IsDone = true }
        };
        var scope = _hook.Resolve(new TicketSprintBoardRequest
        {
            Kind = TicketBoardKind.Scrum,
            Sprints = new[] { active },
            Cards = cards
        });

        scope.ProgressPercent.ShouldBe(50m);

        var counted = _hook.Resolve(new TicketSprintBoardRequest
        {
            Kind = TicketBoardKind.Scrum,
            Sprints = new[] { active },
            Cards = new List<TicketSprintBoardCard>
            {
                new() { SprintId = active.Id, IsDone = true },
                new() { SprintId = active.Id, IsDone = false },
                new() { SprintId = active.Id, IsDone = false }
            }
        });
        counted.ProgressPercent.ShouldBe(33m);
    }

    [Fact]
    public void The_null_hook_does_not_filter_and_the_board_prefers_the_real_hook()
    {
        var active = Sprint("Now", TicketSprintState.Active);
        var request = Request(TicketBoardKind.Scrum, null, active);
        new NullTicketSprintBoardHook().Resolve(request).Applies.ShouldBeFalse();

        var chosen = TicketSprintBoardHook.ForBoard([new NullTicketSprintBoardHook()]);
        chosen.ShouldBeOfType<TicketSprintBoardHook>();
        chosen.Resolve(request).SprintId.ShouldBe(active.Id);
        TicketSprintBoardHook.ForBoard([new NullTicketSprintBoardHook(), _hook]).ShouldBeSameAs(_hook);
    }

    private static TicketSprintBoardRequest Request(TicketBoardKind kind, string? selection, params TicketSprintBoardSprint[] sprints) =>
        new()
        {
            Kind = kind,
            Selection = selection,
            Sprints = sprints
        };

    private static TicketSprintBoardSprint Sprint(string name, TicketSprintState state) => new()
    {
        Id = Guid.NewGuid(),
        Name = name,
        Goal = name + " goal",
        StartOn = new DateTime(2026, 12, 1, 0, 0, 0, DateTimeKind.Utc),
        EndOn = new DateTime(2026, 12, 14, 0, 0, 0, DateTimeKind.Utc),
        State = state
    };
}
