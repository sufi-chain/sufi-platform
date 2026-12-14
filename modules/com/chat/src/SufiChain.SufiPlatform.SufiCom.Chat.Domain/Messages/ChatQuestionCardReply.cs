using Volo.Abp;
using Volo.Abp.Domain.Entities;
using Volo.Abp.MultiTenancy;
using SufiChain.SufiPlatform.SufiCom.Chat;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Messages;

public class ChatQuestionCardReply : Entity<Guid>, IMultiTenant
{
    public virtual Guid? TenantId { get; protected set; }

    public virtual Guid QuestionCardId { get; protected set; }

    public virtual int SortOrder { get; protected set; }

    public virtual string Value { get; protected set; } = string.Empty;

    public virtual string Label { get; protected set; } = string.Empty;

    protected ChatQuestionCardReply()
    {
    }

    public ChatQuestionCardReply(Guid id, int sortOrder, string value, string label)
        : base(id)
    {
        SortOrder = sortOrder;
        Value = Check.NotNullOrWhiteSpace(value, nameof(value), ChatConsts.MaxQuestionCardReplyValueLength).Trim();
        Label = Check.NotNullOrWhiteSpace(label, nameof(label), ChatConsts.MaxQuestionCardReplyLabelLength).Trim();
    }

    internal virtual void Attach(Guid questionCardId, Guid? tenantId)
    {
        QuestionCardId = questionCardId;
        TenantId = tenantId;
    }
}
