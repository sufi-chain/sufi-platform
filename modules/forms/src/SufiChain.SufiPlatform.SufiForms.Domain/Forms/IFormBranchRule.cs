using SufiChain.SufiPlatform.SufiForms.Enums;

namespace SufiChain.SufiPlatform.SufiForms.Forms;

/// <summary>
/// A show, skip, or next rule. Field rules and page rules share this shape.
/// </summary>
public interface IFormBranchRule
{
    Guid Id { get; }

    int SortOrder { get; }

    FormBranchConditionKind ConditionKind { get; }

    string? ConditionFieldKey { get; }

    string? ConditionValue { get; }

    FormBranchAction Action { get; }

    string? TargetKey { get; }
}
