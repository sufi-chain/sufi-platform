using SufiChain.SufiPlatform.SufiWorks.Ticketing.Tickets;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Workflows;

namespace SufiChain.SufiPlatform.SufiWorks.Ticketing.Automation;

/// <summary>
/// Sole dispatch point for post-creation ticket automation. Application services call
/// only this interface; engines are never called directly. An Elsa-backed orchestrator
/// can replace the default implementation via <c>[Dependency(ReplaceServices = true)]</c>
/// without changing domain or application code.
/// </summary>
public interface ITicketAutomationOrchestrator
{
    Task OnTicketCreatedAsync(TicketAutomationContext context, CancellationToken cancellationToken = default);

    Task OnTransitionAsync(TicketAutomationContext context, TicketWorkflowTransitionInfo transition, CancellationToken cancellationToken = default);

    Task OnSlaThresholdAsync(TicketAutomationContext context, SlaThresholdKind kind, CancellationToken cancellationToken = default);

    Task OnCommentAddedAsync(TicketAutomationContext context, Guid commentId, bool isInternalNote, CancellationToken cancellationToken = default);

    Task OnAssignmentChangedAsync(TicketAutomationContext context, Guid? previousAgentId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Recomputes response/resolution due dates from the current SLA policy and calendar.
    /// Used to heal tickets that were seeded against a calendar with no working hours
    /// (<see cref="DateTime.MaxValue"/> sentinels).
    /// </summary>
    Task RefreshSlaDueDatesAsync(TicketAutomationContext context, CancellationToken cancellationToken = default);
}
