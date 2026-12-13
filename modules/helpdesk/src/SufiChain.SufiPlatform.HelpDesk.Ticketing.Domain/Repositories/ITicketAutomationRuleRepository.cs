using SufiChain.SufiPlatform.HelpDesk.Ticketing.Automation;
using Volo.Abp.Domain.Repositories;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Repositories;

public interface ITicketAutomationRuleRepository : IRepository<TicketAutomationRule, Guid>
{
    Task<TicketAutomationRule?> FindWithDetailsAsync(Guid id, CancellationToken cancellationToken = default);

    Task<List<TicketAutomationRule>> GetListWithDetailsAsync(CancellationToken cancellationToken = default);

    Task<List<TicketAutomationRule>> GetEnabledAsync(
        Guid? projectId,
        TicketAutomationTriggerKind trigger,
        CancellationToken cancellationToken = default);

    Task<List<TicketAutomationRule>> GetEnabledScheduledAsync(CancellationToken cancellationToken = default);
}
