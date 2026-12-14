using SufiChain.SufiPlatform.SufiCom.Chat.Bot.Flows;
using Volo.Abp;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Bot.Sessions;

/// <summary>
/// Checks a submitted answer against the session's current flow and path before it is stored.
/// </summary>
public static class BotAnswerChecker
{
    public static void EnsureAcceptable(
        BotSessionState session,
        BotIntakeFlow flow,
        string stepKey,
        string? selectedOptionValue,
        string? answerText,
        bool isCustomAnswer)
    {
        if (flow.Id != session.FlowId ||
            !string.Equals(session.CurrentStepKey, stepKey, StringComparison.OrdinalIgnoreCase) ||
            !IsCurrentPathStep(session, stepKey))
        {
            throw new BusinessException(ChatBotErrorCodes.UnexpectedStep)
                .WithData("expected", session.CurrentStepKey)
                .WithData("actual", stepKey);
        }

        var step = flow.FindStep(stepKey)
            ?? throw new BusinessException(ChatBotErrorCodes.UnexpectedStep)
                .WithData("expected", session.CurrentStepKey)
                .WithData("actual", stepKey);

        var selected = selectedOptionValue.IsNullOrWhiteSpace() ? null : selectedOptionValue.Trim();
        if (selected != null && !HasOption(step, selected))
        {
            throw new BusinessException(ChatBotErrorCodes.UnknownOption)
                .WithData("stepKey", step.Key)
                .WithData("value", selected);
        }

        var text = answerText.IsNullOrWhiteSpace() ? null : answerText.Trim();
        var custom = isCustomAnswer || (IsChoiceStep(step) && selected == null && text != null);
        if (custom && !step.AllowCustomAnswer)
        {
            throw new BusinessException(ChatBotErrorCodes.CustomAnswerNotAllowed)
                .WithData("stepKey", step.Key);
        }
    }

    private static bool IsCurrentPathStep(BotSessionState session, string stepKey)
    {
        return session.Path.Any(step =>
            step.Outcome == BotPathStepOutcome.Waiting &&
            string.Equals(step.StepKey, stepKey, StringComparison.OrdinalIgnoreCase));
    }

    private static bool HasOption(BotIntakeStep step, string selected)
    {
        return step.Options.Any(option => string.Equals(option.Value, selected, StringComparison.OrdinalIgnoreCase));
    }

    private static bool IsChoiceStep(BotIntakeStep step)
    {
        return step.StepType is BotIntakeStepType.SingleChoice
            or BotIntakeStepType.QuestionCard
            or BotIntakeStepType.Confirm;
    }
}
