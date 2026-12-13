using SufiChain.SufiPlatform.HelpDesk.Ticketing.Tickets;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Boards;

public static class TicketBoardRankQueries
{
    public static IQueryable<Ticket> InColumn(this IQueryable<Ticket> query, Guid? projectId, Guid workflowStatusId)
    {
        query = query.Where(ticket => ticket.WorkflowStatusId == workflowStatusId);
        return projectId.HasValue
            ? query.Where(ticket => ticket.ProjectId == projectId.Value)
            : query.Where(ticket => ticket.ProjectId == null);
    }

    public static IQueryable<Ticket> RankedInColumn(
        this IQueryable<Ticket> query,
        Guid? projectId,
        Guid workflowStatusId,
        Guid? excludeTicketId)
    {
        query = query
            .InColumn(projectId, workflowStatusId)
            .Where(ticket => ticket.BoardRank != null && ticket.BoardRank != string.Empty);
        if (excludeTicketId is Guid excluded && excluded != Guid.Empty)
        {
            query = query.Where(ticket => ticket.Id != excluded);
        }

        return query;
    }
}
