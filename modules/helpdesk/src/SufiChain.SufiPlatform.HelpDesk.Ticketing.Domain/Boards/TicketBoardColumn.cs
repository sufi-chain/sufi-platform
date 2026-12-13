using SufiChain.SufiPlatform.HelpDesk.Ticketing;
using Volo.Abp;
using Volo.Abp.Domain.Entities.Auditing;
using Volo.Abp.MultiTenancy;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Boards;

public class TicketBoardColumn : FullAuditedEntity<Guid>, IMultiTenant
{
    public Guid? TenantId { get; protected set; }

    public Guid BoardId { get; protected set; }

    public Guid WorkflowStatusId { get; protected set; }

    public string? Name { get; protected set; }

    public int SortOrder { get; protected set; }

    public int? WipLimit { get; protected set; }

    public TicketBoardWipMode WipMode { get; protected set; }

    protected TicketBoardColumn()
    {
    }

    public TicketBoardColumn(
        Guid id,
        Guid? tenantId,
        Guid boardId,
        Guid workflowStatusId,
        int sortOrder,
        int? wipLimit,
        TicketBoardWipMode wipMode = TicketBoardWipMode.Warn)
        : base(id)
    {
        TenantId = tenantId;
        BoardId = boardId;
        WorkflowStatusId = workflowStatusId;
        Reorder(sortOrder);
        SetWip(wipLimit, wipMode);
    }

    public virtual void SetName(string? name)
    {
        Name = string.IsNullOrWhiteSpace(name)
            ? null
            : Check.Length(name.Trim(), nameof(name), TicketingConsts.MaxWorkflowNameLength);
    }

    public virtual void Reorder(int sortOrder) => SortOrder = sortOrder;

    public virtual void SetWipLimit(int? wipLimit)
    {
        if (wipLimit is < 0)
        {
            throw new BusinessException(TicketingErrorCodes.BoardWipLimitInvalid);
        }

        WipLimit = wipLimit;
    }

    public virtual void SetWip(int? wipLimit, TicketBoardWipMode wipMode)
    {
        SetWipLimit(wipLimit);
        if (!Enum.IsDefined(wipMode))
        {
            throw new BusinessException(TicketingErrorCodes.BoardWipLimitInvalid)
                .WithData(nameof(WipMode), wipMode);
        }

        WipMode = wipMode;
    }
}
