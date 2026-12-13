using SufiChain.SufiPlatform.HelpDesk.Ticketing.Agents;
using Volo.Abp.Domain.Repositories;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Repositories;

public interface IAgentStatusRepository : IRepository<AgentStatus, Guid>
{
    Task<AgentStatus?> FindByUserAsync(Guid userId, Guid? tenantId = null, CancellationToken cancellationToken = default);

    Task<List<AgentStatus>> GetByUsersAsync(List<Guid> userIds, Guid? tenantId = null, CancellationToken cancellationToken = default);
}
