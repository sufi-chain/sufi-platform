using Microsoft.EntityFrameworkCore;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Agents;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.EntityFrameworkCore;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Repositories;
using Volo.Abp.Domain.Repositories.EntityFrameworkCore;
using Volo.Abp.EntityFrameworkCore;

namespace SufiChain.SufiPlatform.SufiWorks.Ticketing.EntityFrameworkCore.Repositories;

public class EfCoreAgentCapacityRepository :
    EfCoreRepository<ITicketingDbContext, AgentCapacity, Guid>,
    IAgentCapacityRepository
{
    public EfCoreAgentCapacityRepository(IDbContextProvider<ITicketingDbContext> dbContextProvider)
        : base(dbContextProvider)
    {
    }

    public virtual async Task<AgentCapacity?> FindByUserAsync(
        Guid userId,
        Guid? tenantId = null,
        CancellationToken cancellationToken = default)
    {
        return await (await GetQueryableAsync())
            .FirstOrDefaultAsync(x => x.UserId == userId, GetCancellationToken(cancellationToken));
    }
}
