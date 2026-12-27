using Microsoft.EntityFrameworkCore;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Agents;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.EntityFrameworkCore;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Repositories;
using Volo.Abp.Domain.Repositories.EntityFrameworkCore;
using Volo.Abp.EntityFrameworkCore;

namespace SufiChain.SufiPlatform.SufiWorks.Ticketing.EntityFrameworkCore.Repositories;

public class EfCoreAgentStatusRepository :
    EfCoreRepository<ITicketingDbContext, AgentStatus, Guid>,
    IAgentStatusRepository
{
    public EfCoreAgentStatusRepository(IDbContextProvider<ITicketingDbContext> dbContextProvider)
        : base(dbContextProvider)
    {
    }

    public virtual async Task<AgentStatus?> FindByUserAsync(
        Guid userId,
        Guid? tenantId = null,
        CancellationToken cancellationToken = default)
    {
        return await (await GetQueryableAsync())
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

        return await (await GetQueryableAsync())
            .Where(x => userIds.Contains(x.UserId))
            .ToListAsync(GetCancellationToken(cancellationToken));
    }
}
