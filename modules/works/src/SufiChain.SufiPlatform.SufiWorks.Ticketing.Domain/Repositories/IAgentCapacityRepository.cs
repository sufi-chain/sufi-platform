using SufiChain.SufiPlatform.SufiWorks.Ticketing.Agents;
using Volo.Abp.Domain.Repositories;

namespace SufiChain.SufiPlatform.SufiWorks.Ticketing.Repositories;

public interface IAgentCapacityRepository : IRepository<AgentCapacity, Guid>
{
    Task<AgentCapacity?> FindByUserAsync(Guid userId, Guid? tenantId = null, CancellationToken cancellationToken = default);
}
