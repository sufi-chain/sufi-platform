using SufiChain.SufiPlatform.HelpDesk.Ticketing.Tickets;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Automation;

public sealed class TicketAutomationFacts
{
    public Guid TicketId { get; init; }
    public Guid? ProjectId { get; init; }
    public Guid? CategoryId { get; init; }
    public Guid? AssignedAgentId { get; init; }
    public Guid? RequesterUserId { get; init; }
    public Guid WorkflowStatusId { get; init; }
    public TicketPriority Priority { get; init; }
    public TicketChannelOrigin Channel { get; init; }
    public string Subject { get; init; } = string.Empty;
    public string Description { get; init; } = string.Empty;
    public TicketAutomationTriggerKind Trigger { get; init; }
    public TicketAutomationField? ChangedField { get; init; }
    public string? PreviousValue { get; init; }
    public string? CurrentValue { get; init; }
    public Guid? FromStatusId { get; init; }
    public Guid? ToStatusId { get; init; }

    public static TicketAutomationFacts FromTicket(
        Ticket ticket,
        TicketAutomationTriggerKind trigger,
        TicketAutomationField? changedField = null,
        string? previousValue = null,
        string? currentValue = null,
        Guid? fromStatusId = null,
        Guid? toStatusId = null)
    {
        return new TicketAutomationFacts
        {
            TicketId = ticket.Id,
            ProjectId = ticket.ProjectId,
            CategoryId = ticket.CategoryId,
            AssignedAgentId = ticket.AssignedAgentId,
            RequesterUserId = ticket.RequesterUserId,
            WorkflowStatusId = ticket.WorkflowStatusId,
            Priority = ticket.Priority,
            Channel = ticket.ChannelOrigin,
            Subject = ticket.Subject ?? string.Empty,
            Description = ticket.Description ?? string.Empty,
            Trigger = trigger,
            ChangedField = changedField,
            PreviousValue = previousValue,
            CurrentValue = currentValue,
            FromStatusId = fromStatusId,
            ToStatusId = toStatusId
        };
    }
}
