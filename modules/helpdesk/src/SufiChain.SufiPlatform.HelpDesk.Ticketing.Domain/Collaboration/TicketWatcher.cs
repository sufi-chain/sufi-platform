using Volo.Abp.Domain.Entities.Auditing;
using Volo.Abp.MultiTenancy;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Collaboration;

public class TicketWatcher : FullAuditedAggregateRoot<Guid>, IMultiTenant
{
    public Guid? TenantId { get; protected set; }

    public Guid TicketId { get; protected set; }

    public Guid UserId { get; protected set; }

    protected TicketWatcher()
    {
    }

    public TicketWatcher(Guid id, Guid? tenantId, Guid ticketId, Guid userId)
        : base(id)
    {
        TenantId = tenantId;
        TicketId = ticketId;
        UserId = userId;
    }
}
