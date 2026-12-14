namespace SufiChain.SufiPlatform.SufiCom.Chat.Bot.Flows;

public sealed class BotAnswerSnapshot
{
    public BotAnswerSnapshot(string stepKey, string? selectedOptionValue, string? answerText, bool isCustomAnswer)
    {
        StepKey = stepKey;
        SelectedOptionValue = selectedOptionValue;
        AnswerText = answerText;
        IsCustomAnswer = isCustomAnswer;
    }

    public string StepKey { get; }

    public string? SelectedOptionValue { get; }

    public string? AnswerText { get; }

    public bool IsCustomAnswer { get; }
}
