using SufiChain.SufiPlatform.HelpDesk.Ticketing;
using Volo.Abp;
using Volo.Abp.Domain.Entities.Auditing;
using Volo.Abp.MultiTenancy;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Workflows;

public class TicketWorkflowTransition : FullAuditedEntity<Guid>, IMultiTenant
{
    public Guid? TenantId { get; protected set; }

    public Guid WorkflowId { get; protected set; }

    /// <summary>Null means the move is allowed from any status in the workflow.</summary>
    public Guid? FromStatusId { get; protected set; }

    public Guid ToStatusId { get; protected set; }

    public string Name { get; protected set; } = string.Empty;

    public string? RequiredPermission { get; protected set; }

    /// <summary>Published SufiForms definition shown before this move. Null means no form.</summary>
    public Guid? FormDefinitionId { get; protected set; }

    public bool RequireComment { get; protected set; }

    protected TicketWorkflowTransition()
    {
    }

    public TicketWorkflowTransition(
        Guid id,
        Guid? tenantId,
        Guid workflowId,
        Guid? fromStatusId,
        Guid toStatusId,
        string name,
        string? requiredPermission)
        : base(id)
    {
        TenantId = tenantId;
        WorkflowId = workflowId;
        FromStatusId = fromStatusId;
        ToStatusId = toStatusId;
        Name = Check.NotNullOrWhiteSpace(name, nameof(name), TicketingConsts.MaxWorkflowTransitionNameLength);
        RequiredPermission = string.IsNullOrWhiteSpace(requiredPermission) ? null : requiredPermission.Trim();
    }

    public virtual void Rename(string name, string? requiredPermission)
    {
        Name = Check.NotNullOrWhiteSpace(name, nameof(name), TicketingConsts.MaxWorkflowTransitionNameLength);
        RequiredPermission = string.IsNullOrWhiteSpace(requiredPermission) ? null : requiredPermission.Trim();
    }

    public virtual void SetScreen(Guid? formDefinitionId, bool requireComment)
    {
        FormDefinitionId = formDefinitionId is null || formDefinitionId == Guid.Empty ? null : formDefinitionId;
        RequireComment = requireComment;
    }

    public virtual void EnsureScreen(
        string? comment,
        IReadOnlyDictionary<string, string?>? fieldValues,
        IReadOnlyCollection<string>? requiredFieldNames)
    {
        if (FormDefinitionId.HasValue && requiredFieldNames == null)
        {
            throw new BusinessException(TicketingErrorCodes.TransitionScreenFormUnavailable)
                .WithData("FormDefinitionId", FormDefinitionId.Value);
        }

        if (RequireComment && string.IsNullOrWhiteSpace(comment))
        {
            throw new BusinessException(TicketingErrorCodes.TransitionScreenCommentRequired);
        }

        foreach (var name in requiredFieldNames ?? Array.Empty<string>())
        {
            if (fieldValues == null ||
                !fieldValues.TryGetValue(name, out var value) ||
                string.IsNullOrWhiteSpace(value))
            {
                throw new BusinessException(TicketingErrorCodes.TransitionScreenFieldRequired)
                    .WithData("0", name)
                    .WithData("Field", name);
            }
        }
    }

    public virtual bool Matches(Guid fromStatusId, Guid toStatusId) =>
        ToStatusId == toStatusId && (FromStatusId == null || FromStatusId == fromStatusId);
}
