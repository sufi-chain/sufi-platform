namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Tickets;

/// <summary>
/// Tickets whose label search text was never filled. Tag links stay the source of the names.
/// </summary>
public static class TicketLabelNameFilter
{
    public static IQueryable<Ticket> Missing(IQueryable<Ticket> tickets, IReadOnlyCollection<Guid> ids)
    {
        if (ids == null || ids.Count == 0)
        {
            return tickets.Where(ticket => false);
        }

        return tickets.Where(ticket => ids.Contains(ticket.Id) && ticket.LabelNames == null);
    }
}
