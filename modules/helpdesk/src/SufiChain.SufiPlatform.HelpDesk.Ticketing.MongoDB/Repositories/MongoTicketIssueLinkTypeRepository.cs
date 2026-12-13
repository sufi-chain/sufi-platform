using MongoDB.Driver.Linq;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Links;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.MongoDB;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Repositories;
using Volo.Abp.Domain.Repositories.MongoDB;
using Volo.Abp.MongoDB;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Repositories;

public class MongoTicketIssueLinkTypeRepository :
    MongoDbRepository<ITicketingMongoDbContext, TicketIssueLinkType, Guid>,
    ITicketIssueLinkTypeRepository
{
    public MongoTicketIssueLinkTypeRepository(IMongoDbContextProvider<ITicketingMongoDbContext> dbContextProvider)
        : base(dbContextProvider)
    {
    }

    public virtual async Task<TicketIssueLinkType?> FindByKeyAsync(string key, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(key))
        {
            return null;
        }

        var normalized = key.Trim().ToLowerInvariant();
        var query = await GetQueryableAsync(GetCancellationToken(cancellationToken));
        return await query.FirstOrDefaultAsync(type => type.Key == normalized, GetCancellationToken(cancellationToken));
    }

    public virtual async Task<List<TicketIssueLinkType>> GetListOrderedAsync(CancellationToken cancellationToken = default)
    {
        var query = await GetQueryableAsync(GetCancellationToken(cancellationToken));
        return await query
            .OrderBy(type => type.Key)
            .ToListAsync(GetCancellationToken(cancellationToken));
    }
}
