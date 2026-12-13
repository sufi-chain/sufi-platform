using System.Text.RegularExpressions;
using SufiChain.SufiPlatform.SufiCom.Chat.Bot.Flows;
using Volo.Abp;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Bot.Questions;

/// <summary>
/// Shared runtime for scripted bot flows, SufiForms-in-chat, and agent questions.
/// Branch rules are evaluated in sort order. The client is never trusted.
/// </summary>
public static class QuestionEngine
{
    public static QuestionStep? FirstVisible(QuestionScript script, IReadOnlyList<QuestionStoredAnswer> history)
    {
        var ordered = script.Steps.ToList();
        if (ordered.Count == 0)
        {
            return null;
        }

        return NextVisible(script, ordered[0].Key, history, new QuestionStoredAnswer());
    }

    public static void EnsureAcceptable(QuestionStep step, string? selected, string? text, bool custom)
    {
        if (selected != null && step.Options.Count > 0 &&
            !step.Options.Any(option => string.Equals(option.Value, selected, StringComparison.OrdinalIgnoreCase)))
        {
            throw new BusinessException(ChatBotErrorCodes.UnknownOption)
                .WithData("stepKey", step.Key)
                .WithData("value", selected);
        }

        if (custom && !step.AllowCustomAnswer)
        {
            throw new BusinessException(ChatBotErrorCodes.CustomAnswerNotAllowed)
                .WithData("stepKey", step.Key);
        }

        var hasValue = selected != null || text != null;
        if (step.Required && !hasValue)
        {
            throw new BusinessException(ChatBotErrorCodes.AnswerRequired)
                .WithData("stepKey", step.Key);
        }

        if (!hasValue)
        {
            return;
        }

        var probe = text ?? selected ?? string.Empty;
        if (step.StepType == BotIntakeStepType.Email &&
            (custom || selected == null) &&
            !IsEmail(probe))
        {
            throw new BusinessException(ChatBotErrorCodes.AnswerInvalid)
                .WithData("stepKey", step.Key)
                .WithData("reason", "Email");
        }

        if (step.StepType == BotIntakeStepType.Phone &&
            (custom || selected == null) &&
            !IsPhone(probe))
        {
            throw new BusinessException(ChatBotErrorCodes.AnswerInvalid)
                .WithData("stepKey", step.Key)
                .WithData("reason", "Phone");
        }

        if (step.StepType == BotIntakeStepType.FileUpload && !IsFileId(probe))
        {
            throw new BusinessException(ChatBotErrorCodes.AnswerInvalid)
                .WithData("stepKey", step.Key)
                .WithData("reason", "File");
        }
    }

    public static string? ResolveNextKey(
        QuestionScript script,
        QuestionStep step,
        QuestionStoredAnswer current,
        IReadOnlyList<QuestionStoredAnswer> earlier)
    {
        if (script.Mode == QuestionRunMode.FormDriven)
        {
            return ResolveForm(script, step, current, earlier);
        }

        var intake = ToIntakeStep(step);
        var next = BotFlowNavigator.ResolveNextStepKey(
            intake,
            new BotAnswerSnapshot(step.Key, current.SelectedOptionValue, current.AnswerText, current.IsCustomAnswer),
            earlier.Select(answer => new BotAnswerSnapshot(answer.StepKey, answer.SelectedOptionValue, answer.AnswerText, answer.IsCustomAnswer)));
        return string.IsNullOrWhiteSpace(next) ? null : next;
    }

    private static string? ResolveForm(
        QuestionScript script,
        QuestionStep step,
        QuestionStoredAnswer current,
        IReadOnlyList<QuestionStoredAnswer> earlier)
    {
        var decision = FirstMatch(step.Rules, current, earlier);
        string? target;
        if (decision?.Action == QuestionRuleAction.Next)
        {
            target = string.IsNullOrWhiteSpace(decision.TargetKey) ? null : decision.TargetKey;
        }
        else
        {
            target = string.IsNullOrWhiteSpace(step.DefaultNextStepKey)
                ? NextKeyAfter(script, step.Key)
                : step.DefaultNextStepKey;
        }

        var history = earlier.Concat(new[] { current }).ToList();
        return NextVisible(script, target, history, current)?.Key;
    }

    private static QuestionStep? NextVisible(
        QuestionScript script,
        string? key,
        IReadOnlyList<QuestionStoredAnswer> history,
        QuestionStoredAnswer current)
    {
        var guard = 0;
        while (!string.IsNullOrWhiteSpace(key) && guard++ < script.Steps.Count + 1)
        {
            var candidate = script.Find(key);
            if (candidate == null)
            {
                return null;
            }

            if (IsShown(candidate, current, history))
            {
                return candidate;
            }

            key = NextKeyAfter(script, candidate.Key);
        }

        return null;
    }

    private static bool IsShown(QuestionStep step, QuestionStoredAnswer current, IReadOnlyList<QuestionStoredAnswer> history)
    {
        var decision = FirstMatch(step.Rules, current, history);
        return decision is not { Action: QuestionRuleAction.Skip };
    }

    private static QuestionRule? FirstMatch(
        IReadOnlyList<QuestionRule> rules,
        QuestionStoredAnswer current,
        IReadOnlyList<QuestionStoredAnswer> history)
    {
        foreach (var rule in rules.OrderBy(rule => rule.SortOrder).ThenBy(rule => rule.Id))
        {
            if (Matches(rule, current, history))
            {
                return rule;
            }
        }

        return null;
    }

    private static bool Matches(QuestionRule rule, QuestionStoredAnswer current, IReadOnlyList<QuestionStoredAnswer> history)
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

    private static string? FieldValue(string? fieldKey, QuestionStoredAnswer current, IReadOnlyList<QuestionStoredAnswer> history)
    {
        if (string.IsNullOrWhiteSpace(fieldKey))
        {
            return null;
        }

        if (string.Equals(current.StepKey, fieldKey, StringComparison.OrdinalIgnoreCase))
        {
            return Display(current);
        }

        for (var index = history.Count - 1; index >= 0; index--)
        {
            if (string.Equals(history[index].StepKey, fieldKey, StringComparison.OrdinalIgnoreCase))
            {
                return Display(history[index]);
            }
        }

        return null;
    }

    private static string? Display(QuestionStoredAnswer answer)
    {
        return string.IsNullOrWhiteSpace(answer.AnswerText) ? answer.SelectedOptionValue : answer.AnswerText;
    }

    private static string? NextKeyAfter(QuestionScript script, string key)
    {
        var steps = script.Steps.ToList();
        var index = steps.FindIndex(step => string.Equals(step.Key, key, StringComparison.OrdinalIgnoreCase));
        if (index < 0 || index + 1 >= steps.Count)
        {
            return null;
        }

        return steps[index + 1].Key;
    }

    private static BotIntakeStep ToIntakeStep(QuestionStep step)
    {
        var intake = new BotIntakeStep(
            Guid.NewGuid(),
            step.Key,
            step.StepType,
            BotPresentation.Both,
            step.Prompt,
            0,
            step.AllowCustomAnswer,
            step.DefaultNextStepKey);
        foreach (var option in step.Options)
        {
            intake.AddOption(new BotIntakeStepOption(Guid.NewGuid(), 0, option.Value, option.Label, option.NextStepKey));
        }

        foreach (var rule in step.Rules.Where(rule => rule.Action == QuestionRuleAction.Next))
        {
            intake.AddBranchRule(new BotIntakeBranchRule(
                rule.Id == Guid.Empty ? Guid.NewGuid() : rule.Id,
                rule.SortOrder,
                rule.ConditionKind,
                rule.TargetKey,
                rule.ConditionFieldKey,
                rule.ConditionValue));
        }

        return intake;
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

    private static bool IsEmail(string value)
    {
        return Regex.IsMatch(value, @"^[^@\s]+@[^@\s]+\.[^@\s]+$", RegexOptions.CultureInvariant);
    }

    private static bool IsPhone(string value)
    {
        var digits = value.Count(char.IsDigit);
        return digits >= 6 && value.All(character => char.IsDigit(character) || " +-()".Contains(character));
    }

    private static bool IsFileId(string value)
    {
        return Guid.TryParse(value, out var fileId) && fileId != Guid.Empty;
    }
}
