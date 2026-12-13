using Shouldly;
using SufiChain.SufiPlatform.HelpDesk.Ticketing;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Reports;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Workflows;
using Volo.Abp;
using Xunit;

namespace SufiChain.SufiPlatform.HelpDesk.Tickets;

public class TicketFlowMetricsTests
{
    [Fact]
    public void Cumulative_flow_counts_the_latest_status_before_the_next_midnight()
    {
        var workflow = DefaultServiceWorkflowFactory.Create(null, Guid.NewGuid);
        var statuses = Statuses(workflow);
        var ticketId = Guid.NewGuid();
        var day1 = new DateTime(2026, 12, 1, 0, 0, 0, DateTimeKind.Utc);
        var history = new List<FlowHistory>
        {
            new(ticketId, workflow.RequireByKey(TicketWorkflowStatusKeys.New).Id, day1.AddHours(1)),
            new(ticketId, workflow.RequireByKey(TicketWorkflowStatusKeys.InProgress).Id, day1.AddDays(1).AddHours(2)),
            new(ticketId, workflow.RequireByKey(TicketWorkflowStatusKeys.Closed).Id, day1.AddDays(2).AddHours(3))
        };
        var report = TicketFlowMetrics.BuildCumulativeFlow(
            day1,
            day1.AddDays(2),
            [new FlowTicket(ticketId, "T-1", day1.AddHours(1))],
            statuses,
            history);

        Count(report, day1, TicketWorkflowStatusKeys.New, statuses).ShouldBe(1);
        Count(report, day1.AddDays(1), TicketWorkflowStatusKeys.InProgress, statuses).ShouldBe(1);
        Count(report, day1.AddDays(2), TicketWorkflowStatusKeys.Closed, statuses).ShouldBe(1);
    }

    [Fact]
    public void Cycle_time_ends_at_the_first_final_status_and_skips_cancelled_tickets()
    {
        var workflow = DefaultServiceWorkflowFactory.Create(null, Guid.NewGuid);
        var statuses = Statuses(workflow);
        var moving = Guid.NewGuid();
        var jumped = Guid.NewGuid();
        var cancelled = Guid.NewGuid();
        var created = new DateTime(2026, 12, 1, 8, 0, 0, DateTimeKind.Utc);
        var started = created.AddHours(2);
        var closed = started.AddMinutes(40);
        var history = new List<FlowHistory>
        {
            new(moving, workflow.RequireByKey(TicketWorkflowStatusKeys.New).Id, created),
            new(moving, workflow.RequireByKey(TicketWorkflowStatusKeys.InProgress).Id, started),
            new(moving, workflow.RequireByKey(TicketWorkflowStatusKeys.Resolved).Id, started.AddMinutes(10)),
            new(moving, workflow.RequireByKey(TicketWorkflowStatusKeys.Closed).Id, closed),
            new(jumped, workflow.RequireByKey(TicketWorkflowStatusKeys.New).Id, created),
            new(jumped, workflow.RequireByKey(TicketWorkflowStatusKeys.Closed).Id, created.AddMinutes(10)),
            new(cancelled, workflow.RequireByKey(TicketWorkflowStatusKeys.Cancelled).Id, created.AddHours(1))
        };
        var report = TicketFlowMetrics.BuildCycleTime(
            [
                new FlowTicket(moving, "T-2", created),
                new FlowTicket(jumped, "T-3", created),
                new FlowTicket(cancelled, "T-4", created)
            ],
            statuses,
            history);

        report.CompletedCount.ShouldBe(2);
        report.Items.Single(item => item.TicketId == moving).Minutes.ShouldBe(40);
        report.Items.Single(item => item.TicketId == jumped).StartedAt.ShouldBe(created);
        report.Items.ShouldNotContain(item => item.TicketId == cancelled);
    }

    [Fact]
    public void Average_and_median_use_the_completed_minutes()
    {
        var open = Status(false, false, false);
        var done = Status(false, true, false);
        var created = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        var first = Guid.NewGuid();
        var second = Guid.NewGuid();
        var report = TicketFlowMetrics.BuildCycleTime(
            [new FlowTicket(first, "A", created), new FlowTicket(second, "B", created)],
            [open, done],
            [
                new FlowHistory(first, open.Id, created.AddMinutes(1)),
                new FlowHistory(first, done.Id, created.AddMinutes(11)),
                new FlowHistory(second, open.Id, created.AddMinutes(1)),
                new FlowHistory(second, done.Id, created.AddMinutes(31))
            ]);

        report.AverageMinutes.ShouldBe(20);
        report.MedianMinutes.ShouldBe(20);
    }

    [Fact]
    public void A_range_longer_than_366_days_is_rejected()
    {
        var start = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        Should.Throw<BusinessException>(() => TicketFlowMetrics.BuildCumulativeFlow(
                start,
                start.AddDays(TicketingConsts.MaxReportRangeDays + 1),
                [],
                [],
                []))
            .Code.ShouldBe(TicketingErrorCodes.ReportRangeInvalid);
    }

    private static int Count(CumulativeFlowReport report, DateTime day, string key, IReadOnlyList<FlowStatus> statuses)
    {
        var statusId = statuses.Single(status => status.Key == key).Id;
        return report.Days.Single(item => item.Date == day).Counts.Single(count => count.StatusId == statusId).Count;
    }

    private static List<FlowStatus> Statuses(TicketWorkflow workflow) =>
        workflow.Statuses.Select(status => new FlowStatus(
            status.Id,
            status.Key,
            status.Key,
            status.SortOrder,
            status.IsInitial,
            status.IsFinal,
            status.IsCancelled)).ToList();

    private static FlowStatus Status(bool initial, bool final, bool cancelled) =>
        new(Guid.NewGuid(), initial ? "open" : "done", initial ? "Open" : "Done", initial ? 0 : 1, initial, final, cancelled);
}
