using Microsoft.EntityFrameworkCore;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.EntityFrameworkCore;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Links;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Repositories;
using Volo.Abp.Domain.Repositories.EntityFrameworkCore;
using Volo.Abp.EntityFrameworkCore;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.EntityFrameworkCore.Repositories;

public class EfCoreTicketIssueLinkRepository :
    EfCoreRepository<ITicketingDbContext, TicketIssueLink, Guid>,
    ITicketIssueLinkRepository
{
    public EfCoreTicketIssueLinkRepository(IDbContextProvider<ITicketingDbContext> dbContextProvider)
        : base(dbContextProvider)
    {
    }

    public virtual async Task<List<TicketIssueLink>> GetListByTicketAsync(
        Guid ticketId,
        CancellationToken cancellationToken = default)
    {
        var query = await GetQueryableAsync();
        return await query
            .Where(link => link.SourceTicketId == ticketId || link.TargetTicketId == ticketId)
            .ToListAsync(GetCancellationToken(cancellationToken));
    }

    public virtual async Task<List<TicketIssueLink>> GetListBetweenAsync(
        Guid leftTicketId,
        Guid rightTicketId,
        CancellationToken cancellationToken = default)
    {
        var query = await GetQueryableAsync();
        return await query
            .Where(link =>
                (link.SourceTicketId == leftTicketId && link.TargetTicketId == rightTicketId) ||
                (link.SourceTicketId == rightTicketId && link.TargetTicketId == leftTicketId))
            .ToListAsync(GetCancellationToken(cancellationToken));
    }

    public virtual async Task<Dictionary<Guid, int>> CountByTicketsAsync(
        IReadOnlyCollection<Guid> ticketIds,
        CancellationToken cancellationToken = default)
    {
        if (ticketIds.Count == 0)
        {
            return [];
        }

        var ids = ticketIds.Distinct().ToList();
        var query = await GetQueryableAsync();
        var rows = await query
            .Where(link => ids.Contains(link.SourceTicketId) || ids.Contains(link.TargetTicketId))
            .Select(link => new { link.SourceTicketId, link.TargetTicketId })
            .ToListAsync(GetCancellationToken(cancellationToken));
        return TicketIssueLinkCounts.Count(rows.Select(row => (row.SourceTicketId, row.TargetTicketId)), ids);
    }
}
