using SufiChain.SufiPlatform.SufiForms.Enums;

namespace SufiChain.SufiPlatform.SufiForms.Forms;

/// <summary>
/// First matching show/skip/next rule wins, ordered by sort order then id.
/// No match leaves the field or page visible and in its current order.
/// This is the same branching core as <c>BotFlowNavigator</c>. The chat runtime is a later version.
/// </summary>
public static class FormBranchNavigator
{
    public static FormBranchDecision? Resolve(
        IEnumerable<IFormBranchRule> rules,
        FormBranchAnswer current,
        IEnumerable<FormBranchAnswer>? earlierAnswers = null)
    {
        var history = earlierAnswers?.ToList() ?? new List<FormBranchAnswer>();
        foreach (var rule in rules.OrderBy(rule => rule.SortOrder).ThenBy(rule => rule.Id))
        {
            if (Matches(rule, current, history))
            {
                return new FormBranchDecision(rule.Action, Normalize(rule.TargetKey));
            }
        }

        return null;
    }

    /// <summary>
    /// A field or page with no matching rule stays visible. <see cref="FormBranchAction.Skip"/> hides it.
    /// Show and Next leave it visible. Next only chooses the following key.
    /// </summary>
    public static bool IsShown(
        IEnumerable<IFormBranchRule> rules,
        FormBranchAnswer current,
        IEnumerable<FormBranchAnswer>? earlierAnswers = null)
    {
        var decision = Resolve(rules, current, earlierAnswers);
        return decision is not { Action: FormBranchAction.Skip };
    }

    private static bool Matches(
        IFormBranchRule rule,
        FormBranchAnswer current,
        IReadOnlyList<FormBranchAnswer> history)
    {
        return rule.ConditionKind switch
        {
            FormBranchConditionKind.Always => true,
            FormBranchConditionKind.OptionEquals => EqualsValue(current.SelectedOptionValue, rule.ConditionValue),
            FormBranchConditionKind.AnswerEquals => EqualsValue(current.AnswerText, rule.ConditionValue),
            FormBranchConditionKind.AnswerContains => ContainsValue(current.AnswerText, rule.ConditionValue),
            FormBranchConditionKind.CustomAnswer => current.IsCustomAnswer,
            FormBranchConditionKind.FieldEquals => EqualsValue(FieldValue(rule.ConditionFieldKey, current, history), rule.ConditionValue),
            _ => false
        };
    }

    private static string? FieldValue(string? fieldKey, FormBranchAnswer current, IReadOnlyList<FormBranchAnswer> history)
    {
        if (string.IsNullOrWhiteSpace(fieldKey))
        {
            return null;
        }

        if (string.Equals(current.FieldKey, fieldKey, StringComparison.OrdinalIgnoreCase))
        {
            return DisplayValue(current);
        }

        for (var index = history.Count - 1; index >= 0; index--)
        {
            if (string.Equals(history[index].FieldKey, fieldKey, StringComparison.OrdinalIgnoreCase))
            {
                return DisplayValue(history[index]);
            }
        }

        return null;
    }

    private static string? DisplayValue(FormBranchAnswer answer)
    {
        return string.IsNullOrWhiteSpace(answer.AnswerText) ? answer.SelectedOptionValue : answer.AnswerText;
    }

    private static bool EqualsValue(string? actual, string? expected)
    {
        return !string.IsNullOrWhiteSpace(expected) &&
               string.Equals(actual?.Trim(), expected.Trim(), StringComparison.OrdinalIgnoreCase);
    }

    private static bool ContainsValue(string? actual, string? expected)
    {
        return !string.IsNullOrWhiteSpace(expected) &&
               actual != null &&
               actual.Contains(expected, StringComparison.OrdinalIgnoreCase);
    }

    private static string? Normalize(string? key)
    {
        return string.IsNullOrWhiteSpace(key) ? null : key.Trim();
    }
}

public readonly struct FormBranchDecision
{
    public FormBranchDecision(FormBranchAction action, string? targetKey)
    {
        Action = action;
        TargetKey = targetKey;
    }

    public FormBranchAction Action { get; }

    public string? TargetKey { get; }
}
