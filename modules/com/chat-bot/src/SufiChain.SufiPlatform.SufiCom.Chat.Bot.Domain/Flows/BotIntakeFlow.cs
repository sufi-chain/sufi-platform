using Volo.Abp;
using Volo.Abp.Domain.Entities.Auditing;
using Volo.Abp.MultiTenancy;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Bot.Flows;

public class BotIntakeFlow : FullAuditedAggregateRoot<Guid>, IMultiTenant
{
    public virtual Guid? TenantId { get; protected set; }

    public virtual Guid BotDefinitionId { get; protected set; }

    public virtual int Version { get; protected set; }

    public virtual bool IsPublished { get; protected set; }

    /// <summary>
    /// Set the first time this version is published and never cleared.
    /// Unpublishing only turns off <see cref="IsPublished"/>.
    /// </summary>
    public virtual DateTime? PublishedAt { get; protected set; }

    public virtual ICollection<BotIntakeStep> Steps { get; protected set; } = new List<BotIntakeStep>();

    protected BotIntakeFlow()
    {
    }

    public BotIntakeFlow(Guid id, Guid? tenantId, Guid botDefinitionId, int version)
        : base(id)
    {
        TenantId = tenantId;
        BotDefinitionId = botDefinitionId;
        // Version 0 is a runtime snapshot of a form or agent script. Admin versions start at 1.
        if (version < 0)
        {
            throw new BusinessException(ChatBotErrorCodes.IntakeFlowInvalid)
                .WithData("reason", "VersionRequired");
        }

        Version = version;
    }

    public virtual BotIntakeStep AddStep(BotIntakeStep step)
    {
        EnsureDraft();
        if (Steps.Any(existing => string.Equals(existing.Key, step.Key, StringComparison.OrdinalIgnoreCase)))
        {
            throw new BusinessException(ChatBotErrorCodes.IntakeFlowInvalid)
                .WithData("reason", "DuplicateStepKey")
                .WithData("stepKey", step.Key);
        }

        step.Attach(Id, TenantId);
        Steps.Add(step);
        return step;
    }

    public virtual void ReplaceSteps(IEnumerable<BotIntakeStep> steps)
    {
        EnsureDraft();
        var incoming = steps.ToList();
        Steps.Clear();
        foreach (var step in incoming)
        {
            AddStep(step);
        }
    }

    public virtual BotIntakeStep? FindStep(string key)
    {
        return Steps.FirstOrDefault(step => string.Equals(step.Key, key, StringComparison.OrdinalIgnoreCase));
    }

    public virtual void ValidateGraph()
    {
        if (Steps.Count == 0)
        {
            throw Invalid("StepsRequired");
        }

        var keys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var step in Steps)
        {
            if (!keys.Add(step.Key))
            {
                throw Invalid("DuplicateStepKey", step.Key);
            }

            if (RequiresChoice(step.StepType) && step.Options.Count == 0 && !step.AllowCustomAnswer)
            {
                throw Invalid("ChoiceRequiresOption", step.Key);
            }

            foreach (var rule in step.BranchRules)
            {
                ValidateRule(step.Key, rule);
            }
        }

        foreach (var step in Steps)
        {
            EnsureKnown(step.DefaultNextStepKey, keys);
            foreach (var option in step.Options)
            {
                EnsureKnown(option.NextStepKey, keys);
            }

            foreach (var rule in step.BranchRules)
            {
                EnsureKnown(rule.NextStepKey, keys);
            }
        }
    }

    public virtual void Publish()
    {
        Publish(DateTime.UtcNow);
    }

    public virtual void Publish(DateTime utcNow)
    {
        ValidateGraph();
        IsPublished = true;
        PublishedAt ??= utcNow;
    }

    public virtual void Unpublish()
    {
        IsPublished = false;
    }

    protected virtual void EnsureDraft()
    {
        if (IsPublished || PublishedAt != null)
        {
            throw new BusinessException(ChatBotErrorCodes.PublishedFlowImmutable);
        }
    }

    protected virtual void ValidateRule(string stepKey, BotIntakeBranchRule rule)
    {
        var needsValue = rule.ConditionKind is BotBranchConditionKind.OptionEquals
            or BotBranchConditionKind.AnswerEquals
            or BotBranchConditionKind.AnswerContains
            or BotBranchConditionKind.FieldEquals;
        if (needsValue && rule.ConditionValue.IsNullOrWhiteSpace())
        {
            throw Invalid("ConditionValueRequired", stepKey);
        }

        if (rule.ConditionKind == BotBranchConditionKind.FieldEquals && rule.ConditionFieldKey.IsNullOrWhiteSpace())
        {
            throw Invalid("ConditionFieldRequired", stepKey);
        }
    }

    protected virtual void EnsureKnown(string? key, HashSet<string> keys)
    {
        if (key.IsNullOrWhiteSpace())
        {
            return;
        }

        if (!keys.Contains(key))
        {
            throw Invalid("UnknownNextStep", key);
        }
    }

    protected virtual bool RequiresChoice(BotIntakeStepType stepType)
    {
        return stepType is BotIntakeStepType.SingleChoice or BotIntakeStepType.QuestionCard or BotIntakeStepType.Confirm;
    }

    protected virtual BusinessException Invalid(string reason, string? stepKey = null)
    {
        var exception = new BusinessException(ChatBotErrorCodes.IntakeFlowInvalid)
            .WithData("reason", reason);
        if (!stepKey.IsNullOrWhiteSpace())
        {
            exception.WithData("stepKey", stepKey);
        }

        return exception;
    }
}
