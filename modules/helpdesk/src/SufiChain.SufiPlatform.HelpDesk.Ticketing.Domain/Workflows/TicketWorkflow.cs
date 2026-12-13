using SufiChain.SufiPlatform.HelpDesk.Ticketing;
using Volo.Abp;
using Volo.Abp.Domain.Entities.Auditing;
using Volo.Abp.MultiTenancy;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Workflows;

public class TicketWorkflow : FullAuditedAggregateRoot<Guid>, IMultiTenant
{
    public const string DefaultName = "Default service workflow";

    public Guid? TenantId { get; protected set; }

    public Guid? ProjectId { get; protected set; }

    public string Name { get; protected set; } = string.Empty;

    public bool IsDefault { get; protected set; }

    public TicketWorkflowTemplateKind TemplateKind { get; protected set; }

    public virtual ICollection<TicketWorkflowStatus> Statuses { get; protected set; } = new List<TicketWorkflowStatus>();

    public virtual ICollection<TicketWorkflowTransition> Transitions { get; protected set; } = new List<TicketWorkflowTransition>();

    protected TicketWorkflow()
    {
    }

    public TicketWorkflow(
        Guid id,
        Guid? tenantId,
        string name,
        Guid? projectId,
        bool isDefault,
        TicketWorkflowTemplateKind templateKind = TicketWorkflowTemplateKind.Custom)
        : base(id)
    {
        TenantId = tenantId;
        Name = Check.NotNullOrWhiteSpace(name, nameof(name), TicketingConsts.MaxWorkflowNameLength);
        ProjectId = projectId;
        IsDefault = isDefault;
        TemplateKind = templateKind;
    }

    public virtual TicketWorkflowStatus InitialStatus =>
        Statuses.OrderBy(status => status.SortOrder).FirstOrDefault(status => status.IsInitial)
        ?? throw new BusinessException(TicketingErrorCodes.WorkflowHasNoInitialStatus);

    public virtual void Rename(string name) =>
        Name = Check.NotNullOrWhiteSpace(name, nameof(name), TicketingConsts.MaxWorkflowNameLength);

    public virtual void SetDefault(bool isDefault) => IsDefault = isDefault;

    public virtual void SetTemplateKind(TicketWorkflowTemplateKind templateKind) => TemplateKind = templateKind;

    public virtual void AssignProject(Guid? projectId) => ProjectId = projectId;

    public virtual TicketWorkflowStatus AddStatus(TicketWorkflowStatus status)
    {
        if (status.IsInitial)
        {
            foreach (var existing in Statuses)
            {
                existing.ClearInitial();
            }
        }

        Statuses.Add(status);
        return status;
    }

    public virtual TicketWorkflowStatus GetStatus(Guid statusId) =>
        FindStatus(statusId) ?? throw new BusinessException(TicketingErrorCodes.WorkflowStatusNotFound)
            .WithData("StatusId", statusId);

    public virtual TicketWorkflowStatus? FindStatus(Guid statusId) =>
        Statuses.FirstOrDefault(status => status.Id == statusId);

    public virtual TicketWorkflowStatus RequireByKey(string key) =>
        Statuses.FirstOrDefault(status => string.Equals(status.Key, key, StringComparison.Ordinal))
        ?? throw new BusinessException(TicketingErrorCodes.WorkflowStatusNotFound).WithData("Key", key);

    public virtual TicketWorkflowStatus? FindFirst(Func<TicketWorkflowStatus, bool> predicate) =>
        Statuses.OrderBy(status => status.SortOrder).FirstOrDefault(predicate);

    public virtual void RemoveStatus(Guid statusId)
    {
        var status = GetStatus(statusId);
        Statuses.Remove(status);
        var doomed = Transitions.Where(transition => transition.FromStatusId == statusId || transition.ToStatusId == statusId).ToList();
        foreach (var transition in doomed)
        {
            Transitions.Remove(transition);
        }
    }

    public virtual TicketWorkflowTransition AddTransition(TicketWorkflowTransition transition)
    {
        if (transition.FromStatusId.HasValue)
        {
            GetStatus(transition.FromStatusId.Value);
        }

        GetStatus(transition.ToStatusId);
        Transitions.Add(transition);
        return transition;
    }

    public virtual void RemoveTransition(Guid transitionId)
    {
        var transition = Transitions.FirstOrDefault(item => item.Id == transitionId)
            ?? throw new BusinessException(TicketingErrorCodes.WorkflowTransitionNotFound);
        Transitions.Remove(transition);
    }

    public virtual TicketWorkflowTransition? FindTransition(Guid fromStatusId, Guid toStatusId)
    {
        var exact = Transitions.FirstOrDefault(transition => transition.FromStatusId == fromStatusId && transition.ToStatusId == toStatusId);
        return exact ?? Transitions.FirstOrDefault(transition => transition.FromStatusId == null && transition.ToStatusId == toStatusId);
    }
}
