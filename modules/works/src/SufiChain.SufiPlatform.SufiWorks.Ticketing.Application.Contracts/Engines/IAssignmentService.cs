using SufiChain.SufiPlatform.SufiWorks.Ticketing.Tickets;

namespace SufiChain.SufiPlatform.SufiWorks.Ticketing.Engines;

public class TicketAssignmentContext
{
    public Guid TicketId { get; set; }
    public Guid? TenantId { get; set; }
    public Guid? OrganizationUnitId { get; set; }
    public Guid? WorkQueueId { get; set; }
    public TicketPriority Priority { get; set; }
    public Guid? PreferredAgentId { get; set; }
}

public class AssignmentResult
{
    public bool Assigned { get; set; }
    public Guid? AgentId { get; set; }
    public string Reason { get; set; } = string.Empty;
    public bool RemainsInQueue => !Assigned;
}

/// <summary>
/// Assigns a routed ticket to an eligible agent using least-load + capacity + presence,
/// falling back to the work queue when no agent is eligible.
/// </summary>
public interface IAssignmentService
{
    Task<AssignmentResult> TryAssignAsync(TicketAssignmentContext context, CancellationToken cancellationToken = default);
}
