using SufiChain.SufiPlatform.SufiForms.Enums;
using Volo.Abp;
using Volo.Abp.Domain.Entities;
using Volo.Abp.MultiTenancy;

namespace SufiChain.SufiPlatform.SufiForms.Forms;

public abstract class FormBranchRuleBase : Entity<Guid>, IMultiTenant, IFormBranchRule
{
    public virtual Guid? TenantId { get; protected set; }

    public virtual int SortOrder { get; protected set; }

    public virtual FormBranchConditionKind ConditionKind { get; protected set; }

    public virtual string? ConditionFieldKey { get; protected set; }

    public virtual string? ConditionValue { get; protected set; }

    public virtual FormBranchAction Action { get; protected set; }

    public virtual string? TargetKey { get; protected set; }

    protected FormBranchRuleBase()
    {
    }

    protected FormBranchRuleBase(
        Guid id,
        int sortOrder,
        FormBranchConditionKind conditionKind,
        FormBranchAction action,
        string? targetKey,
        string? conditionFieldKey = null,
        string? conditionValue = null)
        : base(id)
    {
        SortOrder = sortOrder;
        ConditionKind = conditionKind;
        Action = action;
        SetConditionFieldKey(conditionFieldKey);
        SetConditionValue(conditionValue);
        SetTargetKey(targetKey);
    }

    public virtual void SetConditionFieldKey(string? conditionFieldKey)
    {
        ConditionFieldKey = conditionFieldKey.IsNullOrWhiteSpace()
            ? null
            : Check.Length(conditionFieldKey.Trim(), nameof(conditionFieldKey), SufiFormsConsts.MaxConditionFieldLength);
    }

    public virtual void SetConditionValue(string? conditionValue)
    {
        ConditionValue = conditionValue.IsNullOrWhiteSpace()
            ? null
            : Check.Length(conditionValue.Trim(), nameof(conditionValue), SufiFormsConsts.MaxConditionValueLength);
    }

    public virtual void SetTargetKey(string? targetKey)
    {
        TargetKey = targetKey.IsNullOrWhiteSpace()
            ? null
            : Check.Length(targetKey.Trim(), nameof(targetKey), SufiFormsConsts.MaxBranchTargetLength);
    }

    public virtual void CopyFrom(IFormBranchRule source)
    {
        SortOrder = source.SortOrder;
        ConditionKind = source.ConditionKind;
        Action = source.Action;
        SetConditionFieldKey(source.ConditionFieldKey);
        SetConditionValue(source.ConditionValue);
        SetTargetKey(source.TargetKey);
    }
}
