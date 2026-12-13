using SufiChain.SufiPlatform.SufiForms.Enums;

namespace SufiChain.SufiPlatform.SufiForms.Forms;

/// <summary>
/// Walks the visible fields for the answers so far. Skip rules leave a field off the path.
/// A next rule jumps to its target. A null next target ends the form.
/// </summary>
public static class FormFillPath
{
    public static IReadOnlyList<string> Walk(IEnumerable<FormField> fields, IReadOnlyDictionary<string, string?> answers)
    {
        var ordered = fields
            .Where(field => !IsLayout(field.FieldType))
            .OrderBy(field => field.DisplayOrder)
            .ThenBy(field => field.Name, StringComparer.Ordinal)
            .ToList();
        var path = new List<string>();
        var index = 0;
        var guard = 0;
        while (index >= 0 && index < ordered.Count && guard++ <= ordered.Count + 1)
        {
            var field = ordered[index];
            var earlier = path.Select(key => ToAnswer(key, answers)).ToList();
            var current = ToAnswer(field.Name, answers);
            if (!FormBranchNavigator.IsShown(field.BranchRules, current, earlier))
            {
                index++;
                continue;
            }

            path.Add(field.Name);
            var decision = FormBranchNavigator.Resolve(field.BranchRules, current, earlier);
            if (decision is { Action: FormBranchAction.Next })
            {
                if (string.IsNullOrWhiteSpace(decision.Value.TargetKey))
                {
                    break;
                }

                index = ordered.FindIndex(item =>
                    string.Equals(item.Name, decision.Value.TargetKey, StringComparison.OrdinalIgnoreCase));
                continue;
            }

            index++;
        }

        return path;
    }

    private static FormBranchAnswer ToAnswer(string fieldKey, IReadOnlyDictionary<string, string?> answers)
    {
        answers.TryGetValue(fieldKey, out var value);
        return new FormBranchAnswer(fieldKey, value, value, isCustomAnswer: false);
    }

    private static bool IsLayout(FormFieldType type) => type switch
    {
        FormFieldType.Section or FormFieldType.Divider or FormFieldType.HelpText
            or FormFieldType.PageBreak or FormFieldType.WizardStep or FormFieldType.Columns => true,
        _ => false
    };
}
