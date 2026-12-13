using SufiChain.SufiPlatform.HelpDesk.Ticketing.Tickets;
using SufiChain.SufiPlatform.HelpDesk.Ticketing;
using Volo.Abp;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Workflows;

public static class TicketWorkflowTransitionEngine
{
    public static TicketStatusHistory Apply(
        Ticket ticket,
        TicketWorkflow workflow,
        Guid toStatusId,
        DateTime occurredAt,
        Guid? actorUserId,
        Guid historyId,
        TicketEventType eventType,
        IReadOnlySet<string>? grantedPermissions,
        string? resolutionNote = null,
        string? screenComment = null,
        IReadOnlyDictionary<string, string?>? screenFields = null,
        IReadOnlyCollection<string>? requiredFieldNames = null)
    {
        var current = ticket.RequireStatus();
        if (current.WorkflowId != workflow.Id)
        {
            throw new BusinessException(TicketingErrorCodes.InvalidStatusTransition)
                .WithData("Current", current.Key);
        }

        ticket.EnsureNotTerminal();
        var target = workflow.GetStatus(toStatusId);
        var transition = workflow.FindTransition(current.Id, target.Id)
            ?? throw new BusinessException(TicketingErrorCodes.InvalidStatusTransition)
                .WithData("Current", current.Key)
                .WithData("Target", target.Key);

        if (!string.IsNullOrWhiteSpace(transition.RequiredPermission) &&
            (grantedPermissions == null || !grantedPermissions.Contains(transition.RequiredPermission)))
        {
            throw new BusinessException(TicketingErrorCodes.WorkflowTransitionDenied)
                .WithData("Permission", transition.RequiredPermission);
        }

        transition.EnsureScreen(screenComment, screenFields, requiredFieldNames);

        ticket.ApplyWorkflowStatus(current, target, occurredAt, actorUserId, eventType, resolutionNote);
        var history = new TicketStatusHistory(
            historyId,
            ticket.TenantId,
            ticket.Id,
            current.Id,
            target.Id,
            occurredAt,
            actorUserId);
        ticket.AddPendingStatusHistory(history);
        return history;
    }
}
