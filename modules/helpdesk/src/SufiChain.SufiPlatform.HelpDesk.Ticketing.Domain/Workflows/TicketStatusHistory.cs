using Volo.Abp.Domain.Entities.Auditing;
using Volo.Abp.MultiTenancy;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Workflows;

public class TicketStatusHistory : CreationAuditedEntity<Guid>, IMultiTenant
{
    public Guid? TenantId { get; protected set; }

    public Guid TicketId { get; protected set; }

    public Guid? FromStatusId { get; protected set; }

    public Guid ToStatusId { get; protected set; }

    public DateTime At { get; protected set; }

    public Guid? ByUserId { get; protected set; }

    protected TicketStatusHistory()
    {
    }

    public TicketStatusHistory(
        Guid id,
        Guid? tenantId,
        Guid ticketId,
        Guid? fromStatusId,
        Guid toStatusId,
        DateTime at,
        Guid? byUserId)
        : base(id)
    {
        TenantId = tenantId;
        TicketId = ticketId;
        FromStatusId = fromStatusId;
        ToStatusId = toStatusId;
        At = at;
        ByUserId = byUserId;
    }
}
