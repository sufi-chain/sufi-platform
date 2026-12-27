using SufiChain.SufiPlatform.SufiWorks.Ticketing.Automation;

namespace SufiChain.SufiPlatform.SufiWorks.Ticketing.Engines;

public class EscalationContext
{
    public Guid TicketId { get; set; }
    public Guid? TenantId { get; set; }
    public Guid? OrganizationUnitId { get; set; }
    public Guid? CurrentAgentId { get; set; }
    public int Tier { get; set; } = 1;
    public string Reason { get; set; } = string.Empty;
    public SlaThresholdKind? ThresholdKind { get; set; }
}

public class EscalationResult
{
    public bool Reassigned { get; set; }
    public Guid? NewAgentId { get; set; }
    public Guid? NewOrganizationUnitId { get; set; }
    public bool ReferredUp { get; set; }
    public bool Notified { get; set; }
    public string Reason { get; set; } = string.Empty;
}

/// <summary>
/// Event-driven escalation. MVP tier-1 reassigns within team on breach;
/// tier-2 (refer up OU hierarchy) is post-MVP.
/// </summary>
public interface IEscalationEngine
{
    Task<EscalationResult> HandleAsync(EscalationContext context, CancellationToken cancellationToken = default);
}
