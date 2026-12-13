using Volo.Abp;
using Volo.Abp.Domain.Entities;
using Volo.Abp.MultiTenancy;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Bot.Sessions;

public class BotSessionAnswer : Entity<Guid>, IMultiTenant
{
    public virtual Guid? TenantId { get; protected set; }

    public virtual Guid SessionStateId { get; protected set; }

    public virtual int Sequence { get; protected set; }

    public virtual string StepKey { get; protected set; } = string.Empty;

    public virtual Guid? QuestionMessageId { get; protected set; }

    public virtual string? AnswerText { get; protected set; }

    public virtual string? SelectedOptionValue { get; protected set; }

    public virtual bool IsCustomAnswer { get; protected set; }

    public virtual DateTime AnsweredAt { get; protected set; }

    protected BotSessionAnswer()
    {
    }

    public BotSessionAnswer(
        Guid id,
        Guid? tenantId,
        Guid sessionStateId,
        int sequence,
        string stepKey,
        string? answerText,
        string? selectedOptionValue,
        bool isCustomAnswer,
        Guid? questionMessageId,
        DateTime answeredAt)
        : base(id)
    {
        TenantId = tenantId;
        SessionStateId = sessionStateId;
        Sequence = sequence;
        StepKey = Check.NotNullOrWhiteSpace(stepKey, nameof(stepKey), ChatBotConsts.MaxStepKeyLength).Trim();
        AnswerText = answerText.IsNullOrWhiteSpace()
            ? null
            : Check.Length(answerText.Trim(), nameof(answerText), ChatBotConsts.MaxAnswerLength);
        SelectedOptionValue = selectedOptionValue.IsNullOrWhiteSpace()
            ? null
            : Check.Length(selectedOptionValue.Trim(), nameof(selectedOptionValue), ChatBotConsts.MaxOptionValueLength);
        IsCustomAnswer = isCustomAnswer;
        QuestionMessageId = questionMessageId;
        AnsweredAt = answeredAt;
    }
}
