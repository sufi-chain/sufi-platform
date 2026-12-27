namespace SufiChain.SufiPlatform.SufiWorks.Ticketing.Tickets;

/// <summary>
/// Extra ticket-list constraints that sit on top of the stored assignee id and SLA status.
/// A ticket with no real due date is "none", even when its stored status is still the default On track.
/// </summary>
public static class TicketQueueFilter
{
    public static readonly DateTime SentinelDue = DateTime.MaxValue.AddDays(-1);

    public static IQueryable<Ticket> Apply(
        IQueryable<Ticket> query,
        bool unassignedOnly,
        bool withoutSla,
        bool requireSlaDue,
        bool backlogOnly = false,
        Guid? sprintId = null)
    {
        if (unassignedOnly)
        {
            query = query.Where(ticket => ticket.AssignedAgentId == null);
        }

        if (withoutSla)
        {
            query = query.Where(ticket =>
                ticket.SlaStatus == TicketSlaStatus.OnTrack
                && (ticket.ResponseDueAt == null || ticket.ResponseDueAt >= SentinelDue)
                && (ticket.ResolutionDueAt == null || ticket.ResolutionDueAt >= SentinelDue));
        }

        if (requireSlaDue)
        {
            query = query.Where(ticket =>
                (ticket.ResponseDueAt != null && ticket.ResponseDueAt < SentinelDue)
                || (ticket.ResolutionDueAt != null && ticket.ResolutionDueAt < SentinelDue));
        }

        if (backlogOnly)
        {
            query = query.Where(ticket => ticket.SprintId == null);
        }
        else if (sprintId.HasValue && sprintId.Value != Guid.Empty)
        {
            query = query.Where(ticket => ticket.SprintId == sprintId.Value);
        }

        return query;
    }
}
