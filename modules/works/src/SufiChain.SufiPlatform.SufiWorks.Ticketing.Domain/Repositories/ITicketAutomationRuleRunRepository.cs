using SufiChain.SufiPlatform.SufiWorks.Ticketing.Automation;
using Volo.Abp.Domain.Repositories;

namespace SufiChain.SufiPlatform.SufiWorks.Ticketing.Repositories;

public interface ITicketAutomationRuleRunRepository : IRepository<TicketAutomationRuleRun, Guid>
{
    Task<List<TicketAutomationRuleRun>> GetRecentByRuleAsync(
        Guid ruleId,
        int maxResultCount,
        CancellationToken cancellationToken = default);
}
