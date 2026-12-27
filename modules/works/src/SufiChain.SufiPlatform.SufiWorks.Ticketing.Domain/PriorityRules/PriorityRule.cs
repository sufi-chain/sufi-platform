using SufiChain.SufiPlatform.SufiWorks.Ticketing.Priority;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Tickets;
using Volo.Abp;
using Volo.Abp.Domain.Entities.Auditing;
using Volo.Abp.MultiTenancy;

namespace SufiChain.SufiPlatform.SufiWorks.Ticketing.PriorityRules;

/// <summary>
/// Rule-based priority decision. The <c>RuleBasedPriorityEngine</c> evaluates active
/// rules in <see cref="Order"/> and applies the first match's <see cref="ResultPriority"/>.
/// </summary>
public class PriorityRule : FullAuditedAggregateRoot<Guid>, IMultiTenant
{
    public Guid? TenantId { get; protected set; }
    public string Name { get; protected set; } = string.Empty;
    public PriorityRuleCondition Condition { get; protected set; }
    public string? MatchValue { get; protected set; }
    public TicketPriority ResultPriority { get; protected set; }
    public int Order { get; protected set; }
    public bool IsActive { get; protected set; } = true;

    /// <summary>Optional project scope; null = applies to all projects.</summary>
    public Guid? ProjectId { get; protected set; }

    protected PriorityRule()
    {
    }

    public PriorityRule(
        Guid id,
        Guid? tenantId,
        string name,
        PriorityRuleCondition condition,
        TicketPriority resultPriority,
        string? matchValue = null,
        int order = 0,
        Guid? projectId = null)
        : base(id)
    {
        TenantId = tenantId;
        Name = Check.NotNullOrWhiteSpace(name, nameof(name), TicketingConsts.MaxPriorityRuleNameLength);
        Condition = condition;
        ResultPriority = resultPriority;
        MatchValue = matchValue;
        Order = order;
        ProjectId = projectId;
        IsActive = true;
    }

    public virtual void SetName(string name)
    {
        Name = Check.NotNullOrWhiteSpace(name, nameof(name), TicketingConsts.MaxPriorityRuleNameLength);
    }

    public virtual void SetCondition(PriorityRuleCondition condition, string? matchValue)
    {
        Condition = condition;
        MatchValue = matchValue;
    }

    public virtual void SetResultPriority(TicketPriority priority)
    {
        ResultPriority = priority;
    }

    public virtual void SetOrder(int order)
    {
        Order = order;
    }

    public virtual void SetActive(bool active)
    {
        IsActive = active;
    }

    public virtual void SetProjectScope(Guid? projectId)
    {
        ProjectId = projectId;
    }
}
