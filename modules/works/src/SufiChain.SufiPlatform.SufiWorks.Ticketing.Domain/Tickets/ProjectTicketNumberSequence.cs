using Volo.Abp.Domain.Entities;
using Volo.Abp.MultiTenancy;

namespace SufiChain.SufiPlatform.SufiWorks.Ticketing.Tickets;

/// <summary>
/// Per-project ticket counter. One row per project. The tenant-wide
/// <see cref="TicketNumberSequence"/> stays the counter for tickets that have no project key.
/// </summary>
public class ProjectTicketNumberSequence : AggregateRoot<Guid>, IMultiTenant
{
    public Guid? TenantId { get; protected set; }
    public Guid ProjectId { get; protected set; }
    public long LastNumber { get; protected set; }

    protected ProjectTicketNumberSequence()
    {
    }

    public ProjectTicketNumberSequence(Guid id, Guid? tenantId, Guid projectId, long startValue)
        : base(id)
    {
        TenantId = tenantId;
        ProjectId = projectId;
        LastNumber = startValue;
    }

    public virtual long GetNextNumber()
    {
        LastNumber++;
        return LastNumber;
    }
}
