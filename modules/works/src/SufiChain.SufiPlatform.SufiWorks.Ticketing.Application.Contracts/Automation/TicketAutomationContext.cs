using SufiChain.SufiPlatform.SufiWorks.Ticketing.Tickets;

namespace SufiChain.SufiPlatform.SufiWorks.Ticketing.Automation;

/// <summary>
/// Snapshot of a ticket passed to the automation orchestrator. Contains only the
/// fields engines need to decide, so the orchestrator never receives the full aggregate.
/// </summary>
public class TicketAutomationContext
{
    public Guid TicketId { get; set; }
    public Guid? TenantId { get; set; }
    public string TicketNumber { get; set; } = string.Empty;
    public Guid? ProjectId { get; set; }
    public Guid? CategoryId { get; set; }
    public Guid? OrganizationUnitId { get; set; }
    public Guid? AssignedAgentId { get; set; }
    public Guid? RequesterUserId { get; set; }
    public Guid? PrimaryChatSessionId { get; set; }
    public TicketPriority Priority { get; set; }
    public Guid WorkflowStatusId { get; set; }
    public string Subject { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
}
