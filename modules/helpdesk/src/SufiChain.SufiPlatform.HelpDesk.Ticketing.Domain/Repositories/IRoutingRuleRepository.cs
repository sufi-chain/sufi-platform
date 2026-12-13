using SufiChain.SufiPlatform.HelpDesk.Ticketing.Routing;
using Volo.Abp.Domain.Repositories;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Repositories;

public interface IRoutingRuleRepository : IRepository<RoutingRule, Guid>
{
    Task<List<RoutingRule>> GetActiveOrderedAsync(Guid? tenantId, CancellationToken cancellationToken = default);
}
