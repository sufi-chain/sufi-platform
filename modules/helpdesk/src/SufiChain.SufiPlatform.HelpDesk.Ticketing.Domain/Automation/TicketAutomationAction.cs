using Volo.Abp;
using Volo.Abp.Domain.Entities;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Automation;

public class TicketAutomationAction : Entity<Guid>
{
    public Guid RuleId { get; protected set; }
    public int SortOrder { get; protected set; }
    public TicketAutomationActionKind Kind { get; protected set; }
    public Guid? ToWorkflowStatusId { get; protected set; }
    public Guid? AssigneeUserId { get; protected set; }
    public string? CommentBody { get; protected set; }
    public bool CommentIsInternal { get; protected set; } = true;
    public TicketAutomationField? SetField { get; protected set; }
    public string? SetFieldValue { get; protected set; }
    public TicketAutomationNotifyAudience NotifyAudience { get; protected set; }
    public Guid? NotifyUserId { get; protected set; }
    public string? NotifyMessage { get; protected set; }

    protected TicketAutomationAction()
    {
    }

    public TicketAutomationAction(
        Guid id,
        Guid ruleId,
        int sortOrder,
        TicketAutomationActionKind kind,
        Guid? toWorkflowStatusId = null,
        Guid? assigneeUserId = null,
        string? commentBody = null,
        bool commentIsInternal = true,
        TicketAutomationField? setField = null,
        string? setFieldValue = null,
        TicketAutomationNotifyAudience notifyAudience = TicketAutomationNotifyAudience.Assignee,
        Guid? notifyUserId = null,
        string? notifyMessage = null)
        : base(id)
    {
        RuleId = ruleId;
        SortOrder = sortOrder;
        Kind = kind;
        ToWorkflowStatusId = toWorkflowStatusId;
        AssigneeUserId = assigneeUserId;
        CommentBody = string.IsNullOrWhiteSpace(commentBody) ? null : commentBody.Trim();
        CommentIsInternal = commentIsInternal;
        SetField = setField;
        SetFieldValue = string.IsNullOrWhiteSpace(setFieldValue) ? null : setFieldValue.Trim();
        NotifyAudience = notifyAudience;
        NotifyUserId = notifyUserId;
        NotifyMessage = string.IsNullOrWhiteSpace(notifyMessage) ? null : notifyMessage.Trim();
        if (CommentBody != null)
        {
            CommentBody = Check.Length(CommentBody, nameof(commentBody), TicketingConsts.MaxCommentBodyLength);
        }

        if (NotifyMessage != null)
        {
            NotifyMessage = Check.Length(NotifyMessage, nameof(notifyMessage), TicketingConsts.MaxAutomationNotifyMessageLength);
        }

        if (SetFieldValue != null)
        {
            SetFieldValue = Check.Length(SetFieldValue, nameof(setFieldValue), TicketingConsts.MaxAutomationMatchValueLength);
        }

        EnsureValid();
    }

    public virtual void EnsureValid()
    {
        switch (Kind)
        {
            case TicketAutomationActionKind.Transition when ToWorkflowStatusId == null || ToWorkflowStatusId == Guid.Empty:
            case TicketAutomationActionKind.Assign when AssigneeUserId == null || AssigneeUserId == Guid.Empty:
            case TicketAutomationActionKind.Comment when string.IsNullOrWhiteSpace(CommentBody):
            case TicketAutomationActionKind.SetField when SetField == null || string.IsNullOrWhiteSpace(SetFieldValue):
            case TicketAutomationActionKind.Notify when string.IsNullOrWhiteSpace(NotifyMessage):
            case TicketAutomationActionKind.Notify when NotifyAudience == TicketAutomationNotifyAudience.User &&
                                                        (NotifyUserId == null || NotifyUserId == Guid.Empty):
                throw new BusinessException(TicketingErrorCodes.AutomationRuleInvalid)
                    .WithData("Kind", Kind.ToString());
        }
    }
}
