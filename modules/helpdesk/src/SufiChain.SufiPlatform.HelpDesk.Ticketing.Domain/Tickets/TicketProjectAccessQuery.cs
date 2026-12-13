namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Tickets;

public static class TicketProjectAccessQuery
{
    public static IQueryable<Ticket> WhereAccessibleProjects(
        this IQueryable<Ticket> query,
        IReadOnlyCollection<Guid>? projectIds)
    {
        if (projectIds == null)
        {
            return query;
        }

        if (projectIds.Count == 0)
        {
            return query.Where(_ => false);
        }

        var ids = projectIds as IList<Guid> ?? projectIds.ToList();
        return query.Where(ticket => ticket.ProjectId != null && ids.Contains(ticket.ProjectId.Value));
    }
}
