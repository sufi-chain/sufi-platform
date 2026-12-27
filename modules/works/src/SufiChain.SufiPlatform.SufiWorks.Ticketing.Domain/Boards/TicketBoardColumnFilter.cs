using SufiChain.SufiPlatform.SufiWorks.Ticketing.Tickets;

namespace SufiChain.SufiPlatform.SufiWorks.Ticketing.Boards;

public static class TicketBoardColumnFilter
{
    public static IQueryable<Ticket> Apply(
        IQueryable<Ticket> query,
        IReadOnlyCollection<Guid>? ticketIds,
        DateTime? dueOnOrBefore)
    {
        if (ticketIds != null)
        {
            if (ticketIds.Count == 0)
            {
                return query.Where(ticket => false);
            }

            var ids = ticketIds as IList<Guid> ?? ticketIds.ToList();
            query = query.Where(ticket => ids.Contains(ticket.Id));
        }

        if (dueOnOrBefore.HasValue)
        {
            var horizon = dueOnOrBefore.Value;
            query = query.Where(ticket => ticket.DueDate != null && ticket.DueDate <= horizon);
        }

        return query;
    }
}
