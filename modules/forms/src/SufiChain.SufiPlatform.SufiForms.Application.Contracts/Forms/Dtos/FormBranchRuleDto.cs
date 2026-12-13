using SufiChain.SufiPlatform.Application.Dtos;
using SufiChain.SufiPlatform.SufiForms.Enums;

namespace SufiChain.SufiPlatform.SufiForms.Forms.Dtos;

public class FormBranchRuleDto : EntityDto<Guid>
{
    public int SortOrder { get; set; }

    public FormBranchConditionKind ConditionKind { get; set; }

    public string? ConditionFieldKey { get; set; }

    public string? ConditionValue { get; set; }

    public FormBranchAction Action { get; set; }

    public string? TargetKey { get; set; }
}

public class FormBranchRuleInput
{
    public Guid? Id { get; set; }

    public int SortOrder { get; set; }

    public FormBranchConditionKind ConditionKind { get; set; }

    public string? ConditionFieldKey { get; set; }

    public string? ConditionValue { get; set; }

    public FormBranchAction Action { get; set; }

    public string? TargetKey { get; set; }

    public static FormBranchRuleInput From(FormBranchRuleDto rule)
    {
        return new FormBranchRuleInput
        {
            Id = rule.Id,
            SortOrder = rule.SortOrder,
            ConditionKind = rule.ConditionKind,
            ConditionFieldKey = rule.ConditionFieldKey,
            ConditionValue = rule.ConditionValue,
            Action = rule.Action,
            TargetKey = rule.TargetKey
        };
    }
}
