using SufiChain.SufiPlatform.EventBus;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Automation;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.ETOs;
using Volo.Abp.DependencyInjection;
using Volo.Abp.EventBus.Distributed;

namespace SufiChain.SufiPlatform.SufiWorks.Ticketing.Engines;

/// <summary>
/// Drives escalation from SLA threshold ETOs published by <c>SlaScannerWorker</c>.
/// Forwards each event to <see cref="ITicketAutomationOrchestrator.OnSlaThresholdAsync"/>,
/// which calls <see cref="IEscalationEngine"/> (tier-1 reassign) + notifies. Agent-unavailable
/// escalation (tier-2 refer-up) is deferred to Phase 18.
/// </summary>
public class SlaThresholdEventHandler :
    IDistributedEventHandler<SlaAtRiskEto>,
    IDistributedEventHandler<SlaBreachedEto>,
    ITransientDependency
{
    private readonly ITicketAutomationOrchestrator _orchestrator;
    private readonly IDistributedEventIdempotencyStore _idempotencyStore;

    public SlaThresholdEventHandler(
        ITicketAutomationOrchestrator orchestrator,
        IDistributedEventIdempotencyStore idempotencyStore)
    {
        _orchestrator = orchestrator;
        _idempotencyStore = idempotencyStore;
    }

    public virtual async Task HandleEventAsync(SlaAtRiskEto eventData)
    {
        if (eventData.Id != Guid.Empty &&
            !await _idempotencyStore.TryBeginAsync(eventData.Id, eventData.TenantId))
        {
            return;
        }

        await _orchestrator.OnSlaThresholdAsync(ToContext(eventData), SlaThresholdKind.AtRisk);
    }

    public virtual async Task HandleEventAsync(SlaBreachedEto eventData)
    {
        if (eventData.Id != Guid.Empty &&
            !await _idempotencyStore.TryBeginAsync(eventData.Id, eventData.TenantId))
        {
            return;
        }

        await _orchestrator.OnSlaThresholdAsync(ToContext(eventData), SlaThresholdKind.Breached);
    }

    protected virtual TicketAutomationContext ToContext(TicketEto eto)
    {
        return new TicketAutomationContext
        {
            TicketId = eto.TicketId,
            TenantId = eto.TenantId,
            TicketNumber = eto.TicketNumber,
            ProjectId = eto.ProjectId,
            CategoryId = eto.CategoryId,
            OrganizationUnitId = eto.OrganizationUnitId,
            AssignedAgentId = eto.AssigneeId,
            RequesterUserId = eto.RequesterUserId,
            Priority = eto.Priority,
            WorkflowStatusId = eto.WorkflowStatusId,
            CreatedAt = eto.OccurredAt
        };
    }
}
