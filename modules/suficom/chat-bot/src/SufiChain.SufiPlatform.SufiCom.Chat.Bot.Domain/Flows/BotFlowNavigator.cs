namespace SufiChain.SufiPlatform.SufiCom.Chat.Bot.Flows;

/// <summary>
/// Resolves the next step from branch rules, then an option link, then the linear default.
/// A null result means the flow ends. This is the model rule. The runtime engine is a later version.
/// </summary>
public static class BotFlowNavigator
{
    public static string? ResolveNextStepKey(
        BotIntakeStep step,
        BotAnswerSnapshot current,
        IEnumerable<BotAnswerSnapshot>? earlierAnswers = null)
    {
        var history = earlierAnswers?.ToList() ?? new List<BotAnswerSnapshot>();
        foreach (var rule in step.BranchRules.OrderBy(rule => rule.SortOrder).ThenBy(rule => rule.Id))
        {
            if (Matches(rule, current, history))
            {
                return Normalize(rule.NextStepKey);
            }
        }

        if (!string.IsNullOrWhiteSpace(current.SelectedOptionValue))
        {
            var option = step.Options.FirstOrDefault(item =>
                string.Equals(item.Value, current.SelectedOptionValue, StringComparison.OrdinalIgnoreCase));
            if (!string.IsNullOrWhiteSpace(option?.NextStepKey))
            {
                return Normalize(option.NextStepKey);
            }
        }

        return Normalize(step.DefaultNextStepKey);
    }

    private static bool Matches(
        BotIntakeBranchRule rule,
        BotAnswerSnapshot current,
        IReadOnlyList<BotAnswerSnapshot> history)
    {
        return rule.ConditionKind switch
        {
            BotBranchConditionKind.Always => true,
            BotBranchConditionKind.OptionEquals => EqualsValue(current.SelectedOptionValue, rule.ConditionValue),
            BotBranchConditionKind.AnswerEquals => EqualsValue(current.AnswerText, rule.ConditionValue),
            BotBranchConditionKind.AnswerContains => ContainsValue(current.AnswerText, rule.ConditionValue),
            BotBranchConditionKind.CustomAnswer => current.IsCustomAnswer,
            BotBranchConditionKind.FieldEquals => EqualsValue(FieldValue(rule.ConditionFieldKey, current, history), rule.ConditionValue),
            _ => false
        };
    }

    private static string? FieldValue(string? fieldKey, BotAnswerSnapshot current, IReadOnlyList<BotAnswerSnapshot> history)
    {
        if (string.IsNullOrWhiteSpace(fieldKey))
        {
            return null;
        }

        if (string.Equals(current.StepKey, fieldKey, StringComparison.OrdinalIgnoreCase))
        {
            return DisplayValue(current);
        }

        for (var index = history.Count - 1; index >= 0; index--)
        {
            if (string.Equals(history[index].StepKey, fieldKey, StringComparison.OrdinalIgnoreCase))
            {
                return DisplayValue(history[index]);
            }
        }

        return null;
    }

    private static string? DisplayValue(BotAnswerSnapshot answer)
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
