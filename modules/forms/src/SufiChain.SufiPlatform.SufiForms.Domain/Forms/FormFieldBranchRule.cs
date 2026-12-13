using SufiChain.SufiPlatform.SufiForms.Enums;

namespace SufiChain.SufiPlatform.SufiForms.Forms;

public class FormFieldBranchRule : FormBranchRuleBase
{
    public virtual Guid FieldId { get; protected set; }

    protected FormFieldBranchRule()
    {
    }

    public FormFieldBranchRule(
        Guid id,
        int sortOrder,
        FormBranchConditionKind conditionKind,
        FormBranchAction action,
        string? targetKey,
        string? conditionFieldKey = null,
        string? conditionValue = null)
        : base(id, sortOrder, conditionKind, action, targetKey, conditionFieldKey, conditionValue)
    {
    }

    internal virtual void Attach(Guid fieldId, Guid? tenantId)
    {
        FieldId = fieldId;
        TenantId = tenantId;
    }
}
