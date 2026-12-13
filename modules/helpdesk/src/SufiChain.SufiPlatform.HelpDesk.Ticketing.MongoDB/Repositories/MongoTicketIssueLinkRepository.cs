using MongoDB.Driver.Linq;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Links;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.MongoDB;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Repositories;
using Volo.Abp.Domain.Repositories.MongoDB;
using Volo.Abp.MongoDB;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Repositories;

public class MongoTicketIssueLinkRepository :
    MongoDbRepository<ITicketingMongoDbContext, TicketIssueLink, Guid>,
    ITicketIssueLinkRepository
{
    public MongoTicketIssueLinkRepository(IMongoDbContextProvider<ITicketingMongoDbContext> dbContextProvider)
        : base(dbContextProvider)
    {
    }

    public virtual async Task<List<TicketIssueLink>> GetListByTicketAsync(
        Guid ticketId,
        CancellationToken cancellationToken = default)
    {
        var query = await GetQueryableAsync(GetCancellationToken(cancellationToken));
        return await query
            .Where(link => link.SourceTicketId == ticketId || link.TargetTicketId == ticketId)
            .ToListAsync(GetCancellationToken(cancellationToken));
    }

    public virtual async Task<List<TicketIssueLink>> GetListBetweenAsync(
        Guid leftTicketId,
        Guid rightTicketId,
        CancellationToken cancellationToken = default)
    {
        var query = await GetQueryableAsync(GetCancellationToken(cancellationToken));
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
        var query = await GetQueryableAsync(GetCancellationToken(cancellationToken));
        var rows = await query
            .Where(link => ids.Contains(link.SourceTicketId) || ids.Contains(link.TargetTicketId))
            .ToListAsync(GetCancellationToken(cancellationToken));
        return TicketIssueLinkCounts.Count(rows.Select(row => (row.SourceTicketId, row.TargetTicketId)), ids);
    }
}
