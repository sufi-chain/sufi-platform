namespace SufiChain.SufiPlatform.SufiCom.Chat.Bot.Questions;

public sealed class QuestionOption
{
    public string Value { get; init; } = string.Empty;

    public string Label { get; init; } = string.Empty;

    public string? NextStepKey { get; init; }
}

public sealed class QuestionRule
{
    public Guid Id { get; init; }

    public int SortOrder { get; init; }

    public BotBranchConditionKind ConditionKind { get; init; }

    public string? ConditionFieldKey { get; init; }

    public string? ConditionValue { get; init; }

    public QuestionRuleAction Action { get; init; } = QuestionRuleAction.Next;

    public string? TargetKey { get; init; }
}

public sealed class QuestionStep
{
    public string Key { get; init; } = string.Empty;

    public string Prompt { get; init; } = string.Empty;

    public BotIntakeStepType StepType { get; init; }

    public bool AllowCustomAnswer { get; init; }

    public bool Required { get; init; } = true;

    public string? DefaultNextStepKey { get; init; }

    public IReadOnlyList<QuestionOption> Options { get; init; } = Array.Empty<QuestionOption>();

    public IReadOnlyList<QuestionRule> Rules { get; init; } = Array.Empty<QuestionRule>();
}

/// <summary>
/// One ordered script. Scripted and agent runs use the ChatBot branch core.
/// Form runs add show/skip before that core.
/// </summary>
public sealed class QuestionScript
{
    public QuestionRunMode Mode { get; init; }

    public IReadOnlyList<QuestionStep> Steps { get; init; } = Array.Empty<QuestionStep>();

    public QuestionStep? Find(string? key)
    {
        if (string.IsNullOrWhiteSpace(key))
        {
            return null;
        }

        return Steps.FirstOrDefault(step => string.Equals(step.Key, key, StringComparison.OrdinalIgnoreCase));
    }
}
