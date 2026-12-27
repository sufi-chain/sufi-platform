using MongoDB.Driver.Linq;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.MongoDB;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Repositories;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Routing;
using Volo.Abp.Domain.Repositories.MongoDB;
using Volo.Abp.MongoDB;

namespace SufiChain.SufiPlatform.SufiWorks.Ticketing.Repositories;

public class MongoRoutingRuleRepository :
    MongoDbRepository<ITicketingMongoDbContext, RoutingRule, Guid>,
    IRoutingRuleRepository
{
    public MongoRoutingRuleRepository(IMongoDbContextProvider<ITicketingMongoDbContext> dbContextProvider)
        : base(dbContextProvider)
    {
    }

    public virtual async Task<List<RoutingRule>> GetActiveOrderedAsync(
        Guid? tenantId,
        CancellationToken cancellationToken = default)
    {
        return await (await GetQueryableAsync(GetCancellationToken(cancellationToken)))
            .Where(x => x.IsActive)
            .OrderBy(x => x.Order)
            .ThenBy(x => x.Name)
            .ToListAsync(GetCancellationToken(cancellationToken));
    }
}
