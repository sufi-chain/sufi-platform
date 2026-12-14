using SufiChain.SufiPlatform.SufiCom.Chat.Bot.Flows;
using Volo.Abp;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Bot.Questions;

public sealed class QuestionPathEntry
{
    public string StepKey { get; init; } = string.Empty;

    public BotPathStepOutcome Outcome { get; set; }

    public DateTime EnteredAt { get; init; }

    public DateTime? LeftAt { get; set; }
}

public sealed class QuestionStoredAnswer
{
    public string StepKey { get; init; } = string.Empty;

    public string? AnswerText { get; init; }

    public string? SelectedOptionValue { get; init; }

    public bool IsCustomAnswer { get; init; }
}

/// <summary>
/// In-memory path state for one question run. The orchestrator copies the same
/// answers onto <see cref="Sessions.BotSessionState"/> so a later request can resume.
/// </summary>
public sealed class QuestionRun
{
    public BotSessionStatus Status { get; private set; } = BotSessionStatus.Intake;

    public string? CurrentStepKey { get; private set; }

    public List<QuestionPathEntry> Path { get; } = new();

    public List<QuestionStoredAnswer> Answers { get; } = new();

    public static QuestionRun Restore(
        BotSessionStatus status,
        string? currentStepKey,
        IEnumerable<QuestionStoredAnswer> answers,
        IEnumerable<QuestionPathEntry> path)
    {
        var run = new QuestionRun
        {
            Status = status,
            CurrentStepKey = currentStepKey
        };
        run.Answers.AddRange(answers);
        run.Path.AddRange(path);
        return run;
    }

    public static QuestionRun Start(QuestionScript script, DateTime utcNow)
    {
        var run = new QuestionRun();
        var first = QuestionEngine.FirstVisible(script, Array.Empty<QuestionStoredAnswer>());
        if (first == null)
        {
            run.Status = BotSessionStatus.Completed;
            return run;
        }

        run.Enter(first.Key, utcNow);
        return run;
    }

    public QuestionStep? Current(QuestionScript script)
    {
        return Status == BotSessionStatus.AwaitingUserInput ? script.Find(CurrentStepKey) : null;
    }

    public void Answer(
        QuestionScript script,
        string stepKey,
        string? selectedOptionValue,
        string? answerText,
        bool isCustomAnswer,
        DateTime utcNow,
        bool handOffOnComplete = false)
    {
        if (Status != BotSessionStatus.AwaitingUserInput)
        {
            throw new BusinessException(ChatBotErrorCodes.SessionNotWaiting);
        }

        var step = script.Find(stepKey)
            ?? throw new BusinessException(ChatBotErrorCodes.UnexpectedStep)
                .WithData("expected", CurrentStepKey)
                .WithData("actual", stepKey);
        if (!string.Equals(CurrentStepKey, step.Key, StringComparison.OrdinalIgnoreCase))
        {
            throw new BusinessException(ChatBotErrorCodes.UnexpectedStep)
                .WithData("expected", CurrentStepKey)
                .WithData("actual", stepKey);
        }

        var selected = string.IsNullOrWhiteSpace(selectedOptionValue) ? null : selectedOptionValue.Trim();
        var text = string.IsNullOrWhiteSpace(answerText) ? null : answerText.Trim();
        var custom = isCustomAnswer || (IsChoice(step) && selected == null && text != null);
        QuestionEngine.EnsureAcceptable(step, selected, text, custom);

        var stored = new QuestionStoredAnswer
        {
            StepKey = step.Key,
            AnswerText = text,
            SelectedOptionValue = selected,
            IsCustomAnswer = custom
        };
        var next = QuestionEngine.ResolveNextKey(script, step, stored, Answers);
        var branched = !string.Equals(next ?? string.Empty, step.DefaultNextStepKey ?? string.Empty, StringComparison.OrdinalIgnoreCase);
        Answers.Add(stored);
        CompleteWaiting(step.Key, utcNow, branched ? BotPathStepOutcome.Branched : BotPathStepOutcome.Advanced);

        if (string.IsNullOrWhiteSpace(next) || script.Find(next) == null)
        {
            Status = handOffOnComplete ? BotSessionStatus.HandedOff : BotSessionStatus.Completed;
            CurrentStepKey = null;
            return;
        }

        Enter(next, utcNow);
    }

    private void Enter(string stepKey, DateTime utcNow)
    {
        CurrentStepKey = stepKey;
        Status = BotSessionStatus.AwaitingUserInput;
        Path.Add(new QuestionPathEntry
        {
            StepKey = stepKey,
            Outcome = BotPathStepOutcome.Waiting,
            EnteredAt = utcNow
        });
    }

    private void CompleteWaiting(string stepKey, DateTime utcNow, BotPathStepOutcome outcome)
    {
        var waiting = Path.LastOrDefault(step =>
            string.Equals(step.StepKey, stepKey, StringComparison.OrdinalIgnoreCase) &&
            step.Outcome == BotPathStepOutcome.Waiting);
        if (waiting == null)
        {
            return;
        }

        waiting.Outcome = outcome;
        waiting.LeftAt = utcNow;
    }

    private static bool IsChoice(QuestionStep step)
    {
        return step.StepType is BotIntakeStepType.SingleChoice
            or BotIntakeStepType.QuestionCard
            or BotIntakeStepType.Confirm;
    }
}
