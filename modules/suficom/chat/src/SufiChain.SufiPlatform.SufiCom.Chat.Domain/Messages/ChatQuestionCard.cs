using Volo.Abp;
using Volo.Abp.Domain.Entities.Auditing;
using Volo.Abp.MultiTenancy;
using SufiChain.SufiPlatform.SufiCom.Chat;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Messages;

/// <summary>
/// Structured payload for <see cref="ChatMessageContentKind.QuestionCard"/>.
/// The message row keeps the content kind. The question, quick replies, and answer live here.
/// </summary>
public class ChatQuestionCard : FullAuditedAggregateRoot<Guid>, IMultiTenant
{
    public virtual Guid? TenantId { get; protected set; }

    public virtual Guid MessageId { get; protected set; }

    public virtual Guid SessionId { get; protected set; }

    public virtual string Question { get; protected set; } = string.Empty;

    public virtual bool AllowCustomAnswer { get; protected set; }

    public virtual string? AnswerText { get; protected set; }

    public virtual string? SelectedReplyValue { get; protected set; }

    public virtual DateTime? AnsweredAt { get; protected set; }

    public virtual ICollection<ChatQuestionCardReply> Replies { get; protected set; } = new List<ChatQuestionCardReply>();

    protected ChatQuestionCard()
    {
    }

    public ChatQuestionCard(
        Guid id,
        Guid? tenantId,
        Guid messageId,
        Guid sessionId,
        string question,
        bool allowCustomAnswer)
        : base(id)
    {
        TenantId = tenantId;
        MessageId = messageId;
        SessionId = sessionId;
        SetQuestion(question);
        AllowCustomAnswer = allowCustomAnswer;
    }

    public virtual void SetQuestion(string question)
    {
        Question = Check.NotNullOrWhiteSpace(question, nameof(question), ChatConsts.MaxQuestionCardQuestionLength).Trim();
    }

    public virtual ChatQuestionCardReply AddReply(ChatQuestionCardReply reply)
    {
        if (AnsweredAt != null)
        {
            throw new BusinessException(ChatErrorCodes.QuestionCardAlreadyAnswered);
        }

        reply.Attach(Id, TenantId);
        Replies.Add(reply);
        return reply;
    }

    public virtual void RecordAnswer(string? selectedReplyValue, string? customText, DateTime answeredAt)
    {
        if (AnsweredAt != null)
        {
            throw new BusinessException(ChatErrorCodes.QuestionCardAlreadyAnswered);
        }

        var selected = selectedReplyValue.IsNullOrWhiteSpace() ? null : selectedReplyValue.Trim();
        var custom = customText.IsNullOrWhiteSpace() ? null : customText.Trim();
        if (selected == null && custom == null)
        {
            throw new BusinessException(ChatErrorCodes.MessageContentRequired);
        }

        if (selected != null && Replies.Count > 0 &&
            !Replies.Any(reply => string.Equals(reply.Value, selected, StringComparison.OrdinalIgnoreCase)))
        {
            throw new BusinessException(ChatErrorCodes.UnknownQuickReply)
                .WithData("value", selected);
        }

        if (selected == null && custom != null && !AllowCustomAnswer)
        {
            throw new BusinessException(ChatErrorCodes.CustomAnswerNotAllowed);
        }

        if (custom != null)
        {
            Check.Length(custom, nameof(customText), ChatConsts.MaxQuestionCardAnswerLength);
        }

        SelectedReplyValue = selected == null
            ? null
            : Check.Length(selected, nameof(selectedReplyValue), ChatConsts.MaxQuestionCardReplyValueLength);
        AnswerText = custom ?? Replies.FirstOrDefault(reply =>
            string.Equals(reply.Value, selected, StringComparison.OrdinalIgnoreCase))?.Label;
        AnsweredAt = answeredAt;
        AddLocalEvent(new ChatQuestionCardAnsweredEvent
        {
            MessageId = MessageId,
            SessionId = SessionId,
            TenantId = TenantId,
            SelectedReplyValue = SelectedReplyValue,
            AnswerText = AnswerText
        });
    }
}
