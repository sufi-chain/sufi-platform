using SufiChain.SufiPlatform.HelpDesk.Ticketing.Agents;
using Volo.Abp.Domain.Repositories;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Repositories;

public interface IAgentCapacityRepository : IRepository<AgentCapacity, Guid>
{
    Task<AgentCapacity?> FindByUserAsync(Guid userId, Guid? tenantId = null, CancellationToken cancellationToken = default);
}
