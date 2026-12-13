using Volo.Abp.Domain.Entities.Auditing;
using Volo.Abp.MultiTenancy;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Boards;

public class TicketBoardCardField : FullAuditedEntity<Guid>, IMultiTenant
{
    public Guid? TenantId { get; protected set; }

    public Guid LayoutId { get; protected set; }

    public string FieldKey { get; protected set; } = string.Empty;

    public TicketBoardCardFieldSource Source { get; protected set; }

    public int SortOrder { get; protected set; }

    public bool IsVisible { get; protected set; }

    protected TicketBoardCardField()
    {
    }

    public TicketBoardCardField(
        Guid id,
        Guid? tenantId,
        Guid layoutId,
        string fieldKey,
        TicketBoardCardFieldSource source,
        int sortOrder,
        bool isVisible)
        : base(id)
    {
        TenantId = tenantId;
        LayoutId = layoutId;
        FieldKey = fieldKey;
        Source = source;
        SortOrder = sortOrder;
        IsVisible = isVisible;
    }

    public virtual void Retarget(TicketBoardCardFieldSource source, int sortOrder, bool isVisible)
    {
        Source = source;
        SortOrder = sortOrder;
        IsVisible = isVisible;
    }
}
