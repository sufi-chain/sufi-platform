using SufiChain.SufiPlatform.HelpDesk.Ticketing.Tickets;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Workflows;

/// <summary>
/// Picks the default-workflow status for a ticket whose <see cref="Ticket.WorkflowStatusId"/> is still empty.
/// The old status column is gone, so the closest meaning is read from timeline events and then from
/// timestamps the aggregate still stores. Waiting-for-customer is used when a pause is the only signal,
/// because a paused SLA does not say whether the wait is on the customer or a third party.
/// </summary>
public static class TicketWorkflowStatusBackfill
{
    public static TicketWorkflowStatus Resolve(Ticket ticket, IEnumerable<TicketEvent> events, TicketWorkflow workflow)
    {
        foreach (var timelineEvent in events
                     .Where(item => item.TicketId == ticket.Id)
                     .OrderByDescending(item => item.OccurredAt)
                     .ThenByDescending(item => item.Id))
        {
            if (timelineEvent.ToStatusId is Guid toStatusId)
            {
                var exact = workflow.FindStatus(toStatusId);
                if (exact != null)
                {
                    return exact;
                }
            }

            var key = KeyFor(timelineEvent.EventType);
            if (key != null)
            {
                var match = FindKey(workflow, key);
                if (match != null)
                {
                    return match;
                }
            }
        }

        var fallback = KeyFromTicket(ticket);
        if (fallback != null)
        {
            var match = FindKey(workflow, fallback);
            if (match != null)
            {
                return match;
            }
        }

        return workflow.InitialStatus;
    }

    private static TicketWorkflowStatus? FindKey(TicketWorkflow workflow, string key) =>
        workflow.Statuses.FirstOrDefault(status => string.Equals(status.Key, key, StringComparison.Ordinal));

    private static string? KeyFor(TicketEventType eventType) => eventType switch
    {
        TicketEventType.Cancelled => TicketWorkflowStatusKeys.Cancelled,
        TicketEventType.Closed => TicketWorkflowStatusKeys.Closed,
        TicketEventType.Resolved => TicketWorkflowStatusKeys.Resolved,
        TicketEventType.Reopened => TicketWorkflowStatusKeys.InProgress,
        TicketEventType.Assigned => TicketWorkflowStatusKeys.Assigned,
        TicketEventType.Reassigned => TicketWorkflowStatusKeys.Assigned,
        _ => null
    };

    private static string? KeyFromTicket(Ticket ticket)
    {
        if (ticket.ClosedAt != null)
        {
            return TicketWorkflowStatusKeys.Closed;
        }

        if (ticket.ResolvedAt != null)
        {
            return TicketWorkflowStatusKeys.Resolved;
        }

        if (ticket.SlaPausedSinceAt != null)
        {
            return TicketWorkflowStatusKeys.WaitingCustomer;
        }

        if (ticket.AssignedAgentId != null)
        {
            return TicketWorkflowStatusKeys.Assigned;
        }

        return null;
    }
}
