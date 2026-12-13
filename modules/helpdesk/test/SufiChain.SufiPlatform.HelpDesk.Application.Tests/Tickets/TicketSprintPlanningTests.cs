using Shouldly;
using SufiChain.SufiPlatform.HelpDesk.Ticketing;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Sprints;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Tickets;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Workflows;
using Volo.Abp;
using Xunit;

namespace SufiChain.SufiPlatform.HelpDesk.Tickets;

public class TicketSprintPlanningTests
{
    private static readonly DateTime Now = new(2026, 12, 3, 9, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void Start_activates_one_sprint_and_a_second_active_sprint_is_refused()
    {
        var sprint = NewSprint();
        sprint.Start(Now);
        sprint.State.ShouldBe(TicketSprintState.Active);
        sprint.StartedAt.ShouldBe(Now);

        var error = Should.Throw<BusinessException>(() => TicketSprintPlanner.EnsureNoOtherActive(anotherActiveExists: true));
        error.Code.ShouldBe(TicketingErrorCodes.SprintAlreadyActive);
        Should.Throw<BusinessException>(() => sprint.Start(Now.AddHours(1))).Code.ShouldBe(TicketingErrorCodes.SprintNotPlanned);
    }

    [Fact]
    public void Complete_moves_unfinished_work_and_keeps_finished_tickets()
    {
        var projectId = Guid.NewGuid();
        var sprint = NewSprint(projectId: projectId);
        var next = NewSprint("Next", projectId);
        sprint.Start(Now);
        var open = NewTicket();
        open.SetProjectCategory(projectId, null);
        open.SetPlanningEstimate(5m, 120);
        var done = NewTicket();
        done.SetProjectCategory(projectId, null);
        done.SetPlanningEstimate(3m, 60);

        var addedOpen = TicketSprintPlanner.AddTicket(sprint, open, Guid.NewGuid(), Now);
        var addedDone = TicketSprintPlanner.AddTicket(sprint, done, Guid.NewGuid(), Now.AddMinutes(1));
        done.Assign(Guid.NewGuid(), null, Now);
        done.Start(Now);
        done.Resolve("done", Guid.NewGuid(), Now);
        done.Close(Now);
        TicketSprintPlanner.EnsureMoveTarget(sprint, next);
        var removed = TicketSprintPlanner.RemoveTicket(sprint, open, Guid.NewGuid(), Now.AddHours(1));
        var moved = TicketSprintPlanner.AddTicket(next, open, Guid.NewGuid(), Now.AddHours(1));
        sprint.Complete(Now.AddHours(1));

        open.SprintId.ShouldBe(next.Id);
        done.SprintId.ShouldBe(sprint.Id);
        done.IsTerminal.ShouldBeTrue();
        sprint.State.ShouldBe(TicketSprintState.Completed);
        addedOpen.Kind.ShouldBe(TicketSprintScopeChangeKind.Added);
        addedDone.StoryPointsAfter.ShouldBe(3m);
        removed.Kind.ShouldBe(TicketSprintScopeChangeKind.Removed);
        moved.SprintId.ShouldBe(next.Id);
        Should.Throw<BusinessException>(() => TicketSprintPlanner.AddTicket(sprint, NewTicket(), Guid.NewGuid(), Now))
            .Code.ShouldBe(TicketingErrorCodes.SprintClosed);
    }

    [Fact]
    public void Estimates_reject_negative_values_and_log_a_point_change_inside_a_sprint()
    {
        var sprint = NewSprint();
        sprint.Start(Now);
        var ticket = NewTicket();
        ticket.SetProjectCategory(sprint.ProjectId, null);
        TicketSprintPlanner.AddTicket(sprint, ticket, Guid.NewGuid(), Now);

        var change = TicketSprintPlanner.ChangeEstimate(sprint, ticket, Guid.NewGuid(), 8m, 90, Now.AddMinutes(5));

        ticket.StoryPoints.ShouldBe(8m);
        ticket.OriginalEstimateMinutes.ShouldBe(90);
        change.ShouldNotBeNull();
        change!.Kind.ShouldBe(TicketSprintScopeChangeKind.PointsChanged);
        change.StoryPointsAfter.ShouldBe(8m);
        Should.Throw<BusinessException>(() => ticket.SetPlanningEstimate(-1m, 10))
            .Code.ShouldBe(TicketingErrorCodes.InvalidStoryPoints);
        Should.Throw<BusinessException>(() => ticket.SetPlanningEstimate(1m, -5))
            .Code.ShouldBe(TicketingErrorCodes.InvalidOriginalEstimate);
    }

    [Fact]
    public void Burndown_drops_remaining_when_work_is_finished_and_ideal_reaches_zero()
    {
        var sprint = NewSprint();
        var start = new DateTime(2026, 12, 1, 8, 0, 0, DateTimeKind.Utc);
        sprint.Start(start);
        var ticketId = Guid.NewGuid();
        var changes = new List<TicketSprintScopeChange>
        {
            new(Guid.NewGuid(), null, sprint.ProjectId, sprint.Id, ticketId, TicketSprintScopeChangeKind.Added, 8m, 60, start)
        };
        var outcomes = new List<SprintTicketOutcome>
        {
            new(ticketId, new DateTime(2026, 12, 3, 12, 0, 0, DateTimeKind.Utc), true)
        };

        var chart = TicketSprintCharts.Burndown(sprint, changes, outcomes, new DateTime(2026, 12, 14, 12, 0, 0, DateTimeKind.Utc));

        chart.Commitment.ShouldBe(8m);
        chart.Points.Count.ShouldBeGreaterThan(2);
        chart.Points[0].Remaining.ShouldBe(8m);
        chart.Points[0].Ideal.ShouldBe(8m);
        chart.Points.Last().Ideal.ShouldBe(0m);
        chart.Points.Single(point => point.Day == new DateTime(2026, 12, 3, 0, 0, 0, DateTimeKind.Utc)).Remaining.ShouldBe(0m);
    }

    [Fact]
    public void Velocity_counts_committed_points_and_only_finished_points()
    {
        var sprint = NewSprint();
        var start = new DateTime(2026, 12, 1, 8, 0, 0, DateTimeKind.Utc);
        var end = new DateTime(2026, 12, 14, 18, 0, 0, DateTimeKind.Utc);
        sprint.Start(start);
        sprint.Complete(end);
        var doneId = Guid.NewGuid();
        var openId = Guid.NewGuid();
        var changes = new List<TicketSprintScopeChange>
        {
            new(Guid.NewGuid(), null, sprint.ProjectId, sprint.Id, doneId, TicketSprintScopeChangeKind.Added, 5m, null, start),
            new(Guid.NewGuid(), null, sprint.ProjectId, sprint.Id, openId, TicketSprintScopeChangeKind.Added, 3m, null, start)
        };
        var outcomes = new List<SprintTicketOutcome>
        {
            new(doneId, end.AddHours(-1), true)
        };

        var bars = TicketSprintCharts.Velocity([sprint], changes, outcomes);

        bars.Count.ShouldBe(1);
        bars[0].CommittedPoints.ShouldBe(8m);
        bars[0].CompletedPoints.ShouldBe(5m);
    }

    [Fact]
    public void Epic_progress_uses_child_story_points()
    {
        var epicId = Guid.NewGuid();
        var doneId = Guid.NewGuid();
        var openId = Guid.NewGuid();
        var progress = TicketEpicProgressCalculator.Calculate(
            [
                new TicketEpicMembership
                {
                    EpicTicketId = epicId,
                    EpicSubject = "Billing",
                    ChildTicketIds = [doneId, openId]
                }
            ],
            new Dictionary<Guid, TicketEpicWork>
            {
                [doneId] = new TicketEpicWork { TicketId = doneId, StoryPoints = 5m, OriginalEstimateMinutes = 60, IsDone = true },
                [openId] = new TicketEpicWork { TicketId = openId, StoryPoints = 5m, OriginalEstimateMinutes = 120, IsDone = false }
            });

        progress.Count.ShouldBe(1);
        progress[0].Subject.ShouldBe("Billing");
        progress[0].DonePoints.ShouldBe(5m);
        progress[0].TotalPoints.ShouldBe(10m);
        progress[0].ProgressPercent.ShouldBe(50m);
        progress[0].DoneEstimateMinutes.ShouldBe(60);
    }

    [Fact]
    public async Task Null_epic_source_returns_no_memberships()
    {
        var memberships = await new NullTicketEpicMembershipSource().GetMembershipsAsync(Guid.NewGuid());
        memberships.ShouldBeEmpty();
    }

    private static TicketSprint NewSprint(string name = "Sprint 1", Guid? projectId = null) =>
        new(Guid.NewGuid(), null, projectId ?? Guid.NewGuid(), name, "Ship the backlog", new DateTime(2026, 12, 1), new DateTime(2026, 12, 14));

    private static Ticket NewTicket() => new(
        Guid.NewGuid(),
        "HD-1",
        "Plan the work",
        "Story for the sprint",
        TicketPriority.Normal,
        Guid.NewGuid(),
        "qa@offline.test",
        null,
        DefaultServiceWorkflowFactory.Create(null, Guid.NewGuid));
}
