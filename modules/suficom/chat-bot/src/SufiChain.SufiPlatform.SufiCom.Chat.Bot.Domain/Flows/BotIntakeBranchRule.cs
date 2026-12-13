using Volo.Abp;
using Volo.Abp.Domain.Entities;
using Volo.Abp.MultiTenancy;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Bot.Flows;

public class BotIntakeBranchRule : Entity<Guid>, IMultiTenant
{
    public virtual Guid? TenantId { get; protected set; }

    public virtual Guid StepId { get; protected set; }

    public virtual int SortOrder { get; protected set; }

    public virtual BotBranchConditionKind ConditionKind { get; protected set; }

    public virtual string? ConditionFieldKey { get; protected set; }

    public virtual string? ConditionValue { get; protected set; }

    public virtual string? NextStepKey { get; protected set; }

    protected BotIntakeBranchRule()
    {
    }

    public BotIntakeBranchRule(
        Guid id,
        int sortOrder,
        BotBranchConditionKind conditionKind,
        string? nextStepKey,
        string? conditionFieldKey = null,
        string? conditionValue = null)
        : base(id)
    {
        SortOrder = sortOrder;
        ConditionKind = conditionKind;
        SetConditionFieldKey(conditionFieldKey);
        SetConditionValue(conditionValue);
        SetNextStepKey(nextStepKey);
    }

    public virtual void SetConditionFieldKey(string? conditionFieldKey)
    {
        ConditionFieldKey = conditionFieldKey.IsNullOrWhiteSpace()
            ? null
            : Check.Length(conditionFieldKey.Trim(), nameof(conditionFieldKey), ChatBotConsts.MaxConditionFieldLength);
    }

    public virtual void SetConditionValue(string? conditionValue)
    {
        ConditionValue = conditionValue.IsNullOrWhiteSpace()
            ? null
            : Check.Length(conditionValue.Trim(), nameof(conditionValue), ChatBotConsts.MaxConditionValueLength);
    }

    public virtual void SetNextStepKey(string? nextStepKey)
    {
        NextStepKey = nextStepKey.IsNullOrWhiteSpace()
            ? null
            : Check.Length(nextStepKey.Trim(), nameof(nextStepKey), ChatBotConsts.MaxStepKeyLength);
    }

    internal virtual void Attach(Guid stepId, Guid? tenantId)
    {
        StepId = stepId;
        TenantId = tenantId;
    }
}
