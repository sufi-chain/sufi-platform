using Shouldly;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Tickets;
using Xunit;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Workflows;

namespace SufiChain.SufiPlatform.SufiWorks.Ticketing.Tickets;

public class TicketQueueFilterTests
{
    [Fact]
    public void Assignee_and_sla_filters_partition_the_queue()
    {
        var agent = Guid.NewGuid();
        var mine = Ticket(agent);
        mine.SetSlaDueDates(DateTime.UtcNow.AddHours(2), null);
        mine.UpdateSlaStatus(TicketSlaStatus.OnTrack);

        var breached = Ticket(agent);
        breached.SetSlaDueDates(DateTime.UtcNow.AddHours(-1), null);
        breached.UpdateSlaStatus(TicketSlaStatus.Breached);

        var unassigned = Ticket(null);
        var noClock = Ticket(agent);
        var paused = Ticket(agent);
        paused.UpdateSlaStatus(TicketSlaStatus.Paused);

        var tickets = new[] { mine, breached, unassigned, noClock, paused }.AsQueryable();

        TicketQueueFilter.Apply(tickets, unassignedOnly: true, withoutSla: false, requireSlaDue: false)
            .Select(ticket => ticket.Id).ShouldBe([unassigned.Id]);

        TicketQueueFilter.Apply(tickets, unassignedOnly: false, withoutSla: true, requireSlaDue: false)
            .Select(ticket => ticket.Id).ShouldBe([unassigned.Id, noClock.Id], ignoreOrder: true);

        TicketQueueFilter.Apply(tickets, unassignedOnly: false, withoutSla: false, requireSlaDue: false)
            .Where(ticket => ticket.SlaStatus == TicketSlaStatus.Paused)
            .Select(ticket => ticket.Id).ShouldBe([paused.Id]);

        TicketQueueFilter.Apply(tickets, unassignedOnly: false, withoutSla: false, requireSlaDue: true)
            .Where(ticket => ticket.SlaStatus == TicketSlaStatus.OnTrack)
            .Select(ticket => ticket.Id).ShouldBe([mine.Id]);

        TicketQueueFilter.Apply(tickets, unassignedOnly: false, withoutSla: false, requireSlaDue: false)
            .Where(ticket => ticket.AssignedAgentId == agent && ticket.SlaStatus == TicketSlaStatus.Breached)
            .Select(ticket => ticket.Id).ShouldBe([breached.Id]);
    }

    [Fact]
    public void Sprint_filter_keeps_one_sprint_or_the_backlog()
    {
        var sprintId = Guid.NewGuid();
        var otherId = Guid.NewGuid();
        var inSprint = Ticket(null);
        inSprint.AssignSprint(sprintId);
        var elsewhere = Ticket(null);
        elsewhere.AssignSprint(otherId);
        var backlog = Ticket(null);
        var tickets = new[] { inSprint, elsewhere, backlog }.AsQueryable();

        TicketQueueFilter.Apply(tickets, unassignedOnly: false, withoutSla: false, requireSlaDue: false, backlogOnly: false, sprintId: sprintId)
            .Select(ticket => ticket.Id).ShouldBe([inSprint.Id]);

        TicketQueueFilter.Apply(tickets, unassignedOnly: false, withoutSla: false, requireSlaDue: false, backlogOnly: true, sprintId: sprintId)
            .Select(ticket => ticket.Id).ShouldBe([backlog.Id]);

        TicketQueueFilter.Apply(tickets, unassignedOnly: false, withoutSla: false, requireSlaDue: false)
            .Count().ShouldBe(3);
    }

    private static Ticket Ticket(Guid? agentId)
    {
        var ticket = new Ticket(
            Guid.NewGuid(),
            Guid.NewGuid().ToString("N"),
            "Support request",
            "Private body",
            TicketPriority.Normal,
            Guid.NewGuid(),
            "requester@example.com",
            tenantId: null,
            workflow: DefaultServiceWorkflowFactory.Create(null, Guid.NewGuid));
        if (agentId.HasValue)
        {
            ticket.Assign(agentId.Value, organizationUnitId: null, DateTime.UtcNow);
        }

        return ticket;
    }
}
