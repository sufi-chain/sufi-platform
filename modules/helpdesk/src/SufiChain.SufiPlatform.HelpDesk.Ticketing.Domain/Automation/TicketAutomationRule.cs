using Volo.Abp;
using Volo.Abp.Domain.Entities.Auditing;
using Volo.Abp.MultiTenancy;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Automation;

public class TicketAutomationRule : FullAuditedAggregateRoot<Guid>, IMultiTenant
{
    public const int MinScheduleMinutes = 5;
    public const int MaxScheduleMinutes = 10080;

    public Guid? TenantId { get; protected set; }
    public string Name { get; protected set; } = string.Empty;
    public string? Description { get; protected set; }
    public bool IsEnabled { get; protected set; } = true;
    public Guid? ProjectId { get; protected set; }
    public TicketAutomationTriggerKind Trigger { get; protected set; }
    public Guid? FromWorkflowStatusId { get; protected set; }
    public Guid? ToWorkflowStatusId { get; protected set; }
    public TicketAutomationField? ChangedField { get; protected set; }
    public int? ScheduleIntervalMinutes { get; protected set; }
    public DateTime? LastScheduledAt { get; protected set; }
    public int SortOrder { get; protected set; }

    public virtual ICollection<TicketAutomationCondition> Conditions { get; protected set; } = new List<TicketAutomationCondition>();
    public virtual ICollection<TicketAutomationAction> Actions { get; protected set; } = new List<TicketAutomationAction>();

    protected TicketAutomationRule()
    {
    }

    public TicketAutomationRule(Guid id, Guid? tenantId, string name, TicketAutomationTriggerKind trigger, int sortOrder = 0, Guid? projectId = null)
        : base(id)
    {
        TenantId = tenantId;
        SetName(name);
        Trigger = trigger;
        SortOrder = sortOrder;
        ProjectId = projectId;
        IsEnabled = true;
    }

    public virtual void SetName(string name)
    {
        Name = Check.NotNullOrWhiteSpace(name, nameof(name), TicketingConsts.MaxAutomationRuleNameLength);
    }

    public virtual void SetDescription(string? description)
    {
        Description = string.IsNullOrWhiteSpace(description)
            ? null
            : Check.Length(description.Trim(), nameof(description), TicketingConsts.MaxAutomationRuleDescriptionLength);
    }

    public virtual void SetEnabled(bool enabled) => IsEnabled = enabled;

    public virtual void SetProjectScope(Guid? projectId) => ProjectId = projectId;

    public virtual void SetSortOrder(int sortOrder) => SortOrder = sortOrder;

    public virtual void SetTrigger(
        TicketAutomationTriggerKind trigger,
        Guid? fromStatusId,
        Guid? toStatusId,
        TicketAutomationField? changedField,
        int? scheduleIntervalMinutes)
    {
        Trigger = trigger;
        FromWorkflowStatusId = trigger == TicketAutomationTriggerKind.Transitioned ? NullIfEmpty(fromStatusId) : null;
        ToWorkflowStatusId = trigger == TicketAutomationTriggerKind.Transitioned ? NullIfEmpty(toStatusId) : null;
        ChangedField = trigger == TicketAutomationTriggerKind.FieldChanged ? changedField : null;
        ScheduleIntervalMinutes = trigger == TicketAutomationTriggerKind.Scheduled
            ? ClampSchedule(scheduleIntervalMinutes ?? 60)
            : null;
    }

    public virtual void ReplaceConditions(IReadOnlyList<TicketAutomationCondition> conditions)
    {
        if (conditions.Count > TicketingConsts.MaxAutomationConditions)
        {
            throw new BusinessException(TicketingErrorCodes.AutomationRuleInvalid)
                .WithData("Conditions", conditions.Count);
        }

        Conditions.Clear();
        foreach (var condition in conditions)
        {
            Conditions.Add(condition);
        }
    }

    public virtual void ReplaceActions(IReadOnlyList<TicketAutomationAction> actions)
    {
        if (actions.Count == 0 || actions.Count > TicketingConsts.MaxAutomationActions)
        {
            throw new BusinessException(TicketingErrorCodes.AutomationRuleInvalid)
                .WithData("Actions", actions.Count);
        }

        foreach (var action in actions)
        {
            action.EnsureValid();
        }

        Actions.Clear();
        foreach (var action in actions)
        {
            Actions.Add(action);
        }
    }

    public virtual bool IsDue(DateTime utcNow)
    {
        if (!IsEnabled || Trigger != TicketAutomationTriggerKind.Scheduled)
        {
            return false;
        }

        if (LastScheduledAt == null)
        {
            return true;
        }

        var minutes = ClampSchedule(ScheduleIntervalMinutes ?? 60);
        return utcNow - LastScheduledAt.Value >= TimeSpan.FromMinutes(minutes);
    }

    public virtual void MarkScheduled(DateTime utcNow) => LastScheduledAt = utcNow;

    public static int ClampSchedule(int minutes)
    {
        if (minutes < MinScheduleMinutes)
        {
            return MinScheduleMinutes;
        }

        return minutes > MaxScheduleMinutes ? MaxScheduleMinutes : minutes;
    }

    private static Guid? NullIfEmpty(Guid? id) => id == null || id == Guid.Empty ? null : id;
}
