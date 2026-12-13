using Volo.Abp.Domain.Entities.Auditing;
using Volo.Abp.MultiTenancy;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Budgets;

/// <summary>
/// Per project, or per board when <see cref="BoardId"/> is set.
/// Boards belong to another lane, so the id is stored without a foreign key.
/// The default is off: over-budget work logs are warned about and still accepted.
/// </summary>
public class BudgetWorkLogBlockSetting : FullAuditedAggregateRoot<Guid>, IMultiTenant
{
    public Guid? TenantId { get; protected set; }

    public Guid ProjectId { get; protected set; }

    public Guid? BoardId { get; protected set; }

    public bool BlockWorkLogsWhenOverBudget { get; protected set; }

    protected BudgetWorkLogBlockSetting()
    {
    }

    public BudgetWorkLogBlockSetting(Guid id, Guid? tenantId, Guid projectId, Guid? boardId, bool blockWorkLogsWhenOverBudget)
        : base(id)
    {
        TenantId = tenantId;
        ProjectId = projectId;
        BoardId = boardId is { } board && board != Guid.Empty ? board : null;
        BlockWorkLogsWhenOverBudget = blockWorkLogsWhenOverBudget;
    }

    public virtual void SetBlocked(bool blockWorkLogsWhenOverBudget) =>
        BlockWorkLogsWhenOverBudget = blockWorkLogsWhenOverBudget;
}
