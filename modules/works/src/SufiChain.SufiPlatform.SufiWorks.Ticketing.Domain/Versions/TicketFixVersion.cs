using Volo.Abp.Domain.Entities.Auditing;
using Volo.Abp.MultiTenancy;

namespace SufiChain.SufiPlatform.SufiWorks.Ticketing.Versions;

public class TicketFixVersion : FullAuditedAggregateRoot<Guid>, IMultiTenant
{
    public Guid? TenantId { get; protected set; }

    public Guid TicketId { get; protected set; }

    public Guid VersionId { get; protected set; }

    protected TicketFixVersion()
    {
    }

    public TicketFixVersion(Guid id, Guid? tenantId, Guid ticketId, Guid versionId)
        : base(id)
    {
        TenantId = tenantId;
        TicketId = ticketId;
        VersionId = versionId;
    }
}
