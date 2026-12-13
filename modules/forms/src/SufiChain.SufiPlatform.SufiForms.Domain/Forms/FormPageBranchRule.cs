using SufiChain.SufiPlatform.SufiForms.Enums;

namespace SufiChain.SufiPlatform.SufiForms.Forms;

public class FormPageBranchRule : FormBranchRuleBase
{
    public virtual Guid PageId { get; protected set; }

    protected FormPageBranchRule()
    {
    }

    public FormPageBranchRule(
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

    internal virtual void Attach(Guid pageId, Guid? tenantId)
    {
        PageId = pageId;
        TenantId = tenantId;
    }
}
