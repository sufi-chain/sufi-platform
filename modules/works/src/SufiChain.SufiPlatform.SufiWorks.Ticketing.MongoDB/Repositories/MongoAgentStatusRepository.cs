using MongoDB.Driver.Linq;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Agents;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.MongoDB;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Repositories;
using Volo.Abp.Domain.Repositories.MongoDB;
using Volo.Abp.MongoDB;

namespace SufiChain.SufiPlatform.SufiWorks.Ticketing.Repositories;

public class MongoAgentStatusRepository :
    MongoDbRepository<ITicketingMongoDbContext, AgentStatus, Guid>,
    IAgentStatusRepository
{
    public MongoAgentStatusRepository(IMongoDbContextProvider<ITicketingMongoDbContext> dbContextProvider)
        : base(dbContextProvider)
    {
    }

    public virtual async Task<AgentStatus?> FindByUserAsync(
        Guid userId,
        Guid? tenantId = null,
        CancellationToken cancellationToken = default)
    {
        return await (await GetQueryableAsync(GetCancellationToken(cancellationToken)))
            .FirstOrDefaultAsync(x => x.UserId == userId, GetCancellationToken(cancellationToken));
    }

    public virtual async Task<List<AgentStatus>> GetByUsersAsync(
        List<Guid> userIds,
        Guid? tenantId = null,
        CancellationToken cancellationToken = default)
    {
        if (userIds is null || userIds.Count == 0)
        {
            return [];
        }

        return await (await GetQueryableAsync(GetCancellationToken(cancellationToken)))
            .Where(x => userIds.Contains(x.UserId))
            .ToListAsync(GetCancellationToken(cancellationToken));
    }
}
