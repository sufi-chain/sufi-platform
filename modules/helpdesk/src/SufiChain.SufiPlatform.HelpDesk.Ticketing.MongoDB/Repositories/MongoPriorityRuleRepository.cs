using MongoDB.Driver.Linq;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.MongoDB;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.PriorityRules;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Repositories;
using Volo.Abp.Domain.Repositories.MongoDB;
using Volo.Abp.MongoDB;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Repositories;

public class MongoPriorityRuleRepository :
    MongoDbRepository<ITicketingMongoDbContext, PriorityRule, Guid>,
    IPriorityRuleRepository
{
    public MongoPriorityRuleRepository(IMongoDbContextProvider<ITicketingMongoDbContext> dbContextProvider)
        : base(dbContextProvider)
    {
    }

    public virtual async Task<List<PriorityRule>> GetActiveOrderedAsync(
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
