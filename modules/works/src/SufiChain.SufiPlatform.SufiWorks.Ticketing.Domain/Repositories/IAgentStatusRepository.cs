using SufiChain.SufiPlatform.SufiWorks.Ticketing.Agents;
using Volo.Abp.Domain.Repositories;

namespace SufiChain.SufiPlatform.SufiWorks.Ticketing.Repositories;

public interface IAgentStatusRepository : IRepository<AgentStatus, Guid>
{
    Task<AgentStatus?> FindByUserAsync(Guid userId, Guid? tenantId = null, CancellationToken cancellationToken = default);

    Task<List<AgentStatus>> GetByUsersAsync(List<Guid> userIds, Guid? tenantId = null, CancellationToken cancellationToken = default);
}
