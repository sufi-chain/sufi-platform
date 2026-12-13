using Volo.Abp;
using Volo.Abp.Domain.Entities.Auditing;
using Volo.Abp.MultiTenancy;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Bot.Sessions;

public class BotSessionState : FullAuditedAggregateRoot<Guid>, IMultiTenant
{
    public virtual Guid? TenantId { get; protected set; }

    public virtual Guid ChatSessionId { get; protected set; }

    public virtual Guid BotDefinitionId { get; protected set; }

    public virtual Guid FlowId { get; protected set; }

    public virtual int FlowVersion { get; protected set; }

    public virtual string? CurrentStepKey { get; protected set; }

    public virtual int CurrentStepIndex { get; protected set; }

    public virtual BotSessionStatus Status { get; protected set; }

    public virtual BotChannelType ChannelType { get; protected set; }

    /// <summary>
    /// Visitor id of the chat participant created with this session.
    /// Anonymous callers must present the same value.
    /// </summary>
    public virtual string? AnonymousVisitorId { get; protected set; }

    /// <summary>
    /// Signed-in user who started the session. Authenticated callers must match this id.
    /// </summary>
    public virtual Guid? OwnerUserId { get; protected set; }

    public virtual ICollection<BotSessionPathStep> Path { get; protected set; } = new List<BotSessionPathStep>();

    public virtual ICollection<BotSessionAnswer> Answers { get; protected set; } = new List<BotSessionAnswer>();

    protected BotSessionState()
    {
    }

    public BotSessionState(
        Guid id,
        Guid? tenantId,
        Guid chatSessionId,
        Guid botDefinitionId,
        Guid flowId,
        int flowVersion,
        BotChannelType channelType)
        : base(id)
    {
        TenantId = tenantId;
        ChatSessionId = chatSessionId;
        BotDefinitionId = botDefinitionId;
        FlowId = flowId;
        FlowVersion = flowVersion;
        ChannelType = channelType;
        Status = BotSessionStatus.Intake;
    }

    public virtual void BindOwner(string anonymousVisitorId, Guid? ownerUserId)
    {
        AnonymousVisitorId = Check.NotNullOrWhiteSpace(
            anonymousVisitorId,
            nameof(anonymousVisitorId),
            ChatBotConsts.MaxAnonymousVisitorIdLength).Trim();
        OwnerUserId = ownerUserId;
    }

    public virtual void EnsureCaller(Guid? currentUserId, string? anonymousVisitorId)
    {
        if (currentUserId.HasValue)
        {
            if (OwnerUserId != currentUserId.Value)
            {
                throw new BusinessException(ChatBotErrorCodes.SessionNotOwned);
            }

            return;
        }

        var visitorId = anonymousVisitorId?.Trim();
        if (AnonymousVisitorId.IsNullOrWhiteSpace() ||
            !string.Equals(AnonymousVisitorId, visitorId, StringComparison.Ordinal))
        {
            throw new BusinessException(ChatBotErrorCodes.SessionNotOwned);
        }
    }

    public virtual void EnsureAwaitingStep(string stepKey)
    {
        if (Status != BotSessionStatus.AwaitingUserInput)
        {
            throw new BusinessException(ChatBotErrorCodes.SessionNotWaiting);
        }

        if (!string.Equals(CurrentStepKey, stepKey, StringComparison.OrdinalIgnoreCase))
        {
            throw new BusinessException(ChatBotErrorCodes.UnexpectedStep)
                .WithData("expected", CurrentStepKey)
                .WithData("actual", stepKey);
        }
    }

    public virtual void EnterAwaiting(Guid pathStepId, string stepKey, DateTime utcNow)
    {
        CurrentStepKey = Check.NotNullOrWhiteSpace(stepKey, nameof(stepKey), ChatBotConsts.MaxStepKeyLength).Trim();
        CurrentStepIndex = Path.Count;
        Status = BotSessionStatus.AwaitingUserInput;
        Path.Add(new BotSessionPathStep(pathStepId, TenantId, Id, Path.Count, CurrentStepKey, utcNow));
    }

    public virtual void RecordAnswer(
        Guid answerId,
        string stepKey,
        string? answerText,
        string? selectedOptionValue,
        bool isCustomAnswer,
        Guid? questionMessageId,
        string? nextStepKey,
        Guid? nextPathStepId,
        bool branched,
        DateTime utcNow,
        bool handOffOnComplete = false)
    {
        if (Status != BotSessionStatus.AwaitingUserInput)
        {
            throw new BusinessException(ChatBotErrorCodes.SessionNotWaiting);
        }

        if (!string.Equals(CurrentStepKey, stepKey, StringComparison.OrdinalIgnoreCase))
        {
            throw new BusinessException(ChatBotErrorCodes.UnexpectedStep)
                .WithData("expected", CurrentStepKey)
                .WithData("actual", stepKey);
        }

        Answers.Add(new BotSessionAnswer(
            answerId,
            TenantId,
            Id,
            Answers.Count,
            stepKey,
            answerText,
            selectedOptionValue,
            isCustomAnswer,
            questionMessageId,
            utcNow));

        var waiting = Path.LastOrDefault(step =>
            string.Equals(step.StepKey, stepKey, StringComparison.OrdinalIgnoreCase) &&
            step.Outcome == BotPathStepOutcome.Waiting);
        waiting?.Complete(utcNow, branched ? BotPathStepOutcome.Branched : BotPathStepOutcome.Advanced);

        if (nextStepKey.IsNullOrWhiteSpace())
        {
            Status = handOffOnComplete ? BotSessionStatus.HandedOff : BotSessionStatus.Completed;
            CurrentStepKey = null;
            return;
        }

        if (nextPathStepId == null)
        {
            throw new BusinessException(ChatBotErrorCodes.IntakeFlowInvalid)
                .WithData("reason", "NextPathRequired");
        }

        EnterAwaiting(nextPathStepId.Value, nextStepKey, utcNow);
    }

    public virtual void MarkAiActive()
    {
        Status = BotSessionStatus.AiActive;
    }

    public virtual void HandOff()
    {
        if (Status is BotSessionStatus.Completed or BotSessionStatus.Closed)
        {
            throw new BusinessException(ChatBotErrorCodes.HandoffFailed);
        }

        Status = BotSessionStatus.HandedOff;
    }

    public virtual void Close()
    {
        Status = BotSessionStatus.Closed;
    }
}
