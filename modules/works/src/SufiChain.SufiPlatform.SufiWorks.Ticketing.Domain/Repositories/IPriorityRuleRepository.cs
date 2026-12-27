using SufiChain.SufiPlatform.SufiWorks.Ticketing.PriorityRules;
using Volo.Abp.Domain.Repositories;

namespace SufiChain.SufiPlatform.SufiWorks.Ticketing.Repositories;

public interface IPriorityRuleRepository : IRepository<PriorityRule, Guid>
{
    Task<List<PriorityRule>> GetActiveOrderedAsync(Guid? tenantId, CancellationToken cancellationToken = default);
}
