namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Workflows;

/// <summary>
/// Newest-first page of workflow transitions for one ticket.
/// EF and Mongo both execute this shape through the repository queryable.
/// </summary>
public static class TicketStatusHistoryQuery
{
    public static IQueryable<TicketStatusHistory> ForTicketNewestFirst(IQueryable<TicketStatusHistory> source, Guid ticketId)
    {
        return source
            .Where(row => row.TicketId == ticketId)
            .OrderByDescending(row => row.At)
            .ThenByDescending(row => row.Id);
    }
}
