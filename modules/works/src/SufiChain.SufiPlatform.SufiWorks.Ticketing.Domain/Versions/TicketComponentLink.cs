using Volo.Abp.Domain.Entities.Auditing;
using Volo.Abp.MultiTenancy;

namespace SufiChain.SufiPlatform.SufiWorks.Ticketing.Versions;

public class TicketComponentLink : FullAuditedAggregateRoot<Guid>, IMultiTenant
{
    public Guid? TenantId { get; protected set; }

    public Guid TicketId { get; protected set; }

    public Guid ComponentId { get; protected set; }

    protected TicketComponentLink()
    {
    }

    public TicketComponentLink(Guid id, Guid? tenantId, Guid ticketId, Guid componentId)
        : base(id)
    {
        TenantId = tenantId;
        TicketId = ticketId;
        ComponentId = componentId;
    }
}
