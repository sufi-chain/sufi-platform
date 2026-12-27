using SufiChain.SufiPlatform.SufiWorks.Ticketing.Tickets;

namespace SufiChain.SufiPlatform.SufiWorks.Ticketing.Engines;

public class TicketRoutingContext
{
    public Guid TicketId { get; set; }
    public Guid? TenantId { get; set; }
    public Guid? ProjectId { get; set; }
    public Guid? CategoryId { get; set; }
    public TicketPriority Priority { get; set; }
    public string Subject { get; set; } = string.Empty;
}

public class RoutingResult
{
    public Guid? OrganizationUnitId { get; set; }
    public Guid? WorkQueueId { get; set; }
    public Guid? MatchedRuleId { get; set; }
    public string Reason { get; set; } = string.Empty;
    public bool Routed => OrganizationUnitId != null;
}

/// <summary>
/// Maps (Project, Category) to a team (Organization Unit) and a work queue.
/// </summary>
public interface ITicketRoutingService
{
    Task<RoutingResult> ResolveOuAsync(TicketRoutingContext context, CancellationToken cancellationToken = default);
}
