using MongoDB.Driver.Linq;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Agents;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.MongoDB;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Repositories;
using Volo.Abp.Domain.Repositories.MongoDB;
using Volo.Abp.MongoDB;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Repositories;

public class MongoAgentCapacityRepository :
    MongoDbRepository<ITicketingMongoDbContext, AgentCapacity, Guid>,
    IAgentCapacityRepository
{
    public MongoAgentCapacityRepository(IMongoDbContextProvider<ITicketingMongoDbContext> dbContextProvider)
        : base(dbContextProvider)
    {
    }

    public virtual async Task<AgentCapacity?> FindByUserAsync(
        Guid userId,
        Guid? tenantId = null,
        CancellationToken cancellationToken = default)
    {
        return await (await GetQueryableAsync(GetCancellationToken(cancellationToken)))
            .FirstOrDefaultAsync(x => x.UserId == userId, GetCancellationToken(cancellationToken));
    }
}
