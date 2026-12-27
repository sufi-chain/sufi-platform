using SufiChain.SufiPlatform.SufiWorks.Ticketing.Routing;
using Volo.Abp.Domain.Repositories;

namespace SufiChain.SufiPlatform.SufiWorks.Ticketing.Repositories;

public interface IRoutingRuleRepository : IRepository<RoutingRule, Guid>
{
    Task<List<RoutingRule>> GetActiveOrderedAsync(Guid? tenantId, CancellationToken cancellationToken = default);
}
