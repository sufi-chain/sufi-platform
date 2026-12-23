using Volo.Abp;
using SufiChain.SufiPlatform.SufiCom.Chat.Bot;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Bot.Questions;

/// <summary>
/// Ad-hoc questions the Chat Agent raises. Chat stores the result as one QuestionCard message.
/// This type does not render UI.
/// </summary>
public static class ChatBotQuestionEngine
{
    public const string YesValue = "yes";

    public const string NoValue = "no";

    public static ChatBotQuestionCardDraft Prepare(ChatBotAdHocQuestion question)
    {
        ArgumentNullException.ThrowIfNull(question);
        var prompt = Check.NotNullOrWhiteSpace(question.Prompt, nameof(question.Prompt)).Trim();
        var labels = YesNoLabels(question.Culture);

        return question.Kind switch
        {
            ChatBotQuestionKind.FreeText => new ChatBotQuestionCardDraft
            {
                Prompt = prompt,
                AllowCustomAnswer = true,
                CorrelationKey = question.CorrelationKey
            },
            ChatBotQuestionKind.YesNo => new ChatBotQuestionCardDraft
            {
                Prompt = prompt,
                AllowCustomAnswer = false,
                CorrelationKey = question.CorrelationKey,
                Replies =
                [
                    new ChatBotQuestionOption(YesValue, labels.Yes),
                    new ChatBotQuestionOption(NoValue, labels.No)
                ]
            },
            ChatBotQuestionKind.Choice => PrepareChoice(prompt, question),
            _ => throw new BusinessException(ChatBotErrorCodes.IntakeFlowInvalid)
                .WithData("reason", "UnknownQuestionKind")
        };
    }

    public static ChatBotQuestionResume Read(ChatBotQuestionKind kind, string? selectedReplyValue, string? customText)
    {
        var selected = string.IsNullOrWhiteSpace(selectedReplyValue) ? null : selectedReplyValue.Trim();
        var custom = string.IsNullOrWhiteSpace(customText) ? null : customText.Trim();

        return kind switch
        {
            ChatBotQuestionKind.YesNo => ReadYesNo(selected),
            ChatBotQuestionKind.FreeText => new ChatBotQuestionResume
            {
                Accepted = !string.IsNullOrWhiteSpace(custom),
                Text = custom
            },
            ChatBotQuestionKind.Choice => new ChatBotQuestionResume
            {
                Accepted = !string.IsNullOrWhiteSpace(selected),
                Text = selected ?? custom
            },
            _ => new ChatBotQuestionResume()
        };
    }

    private static ChatBotQuestionCardDraft PrepareChoice(string prompt, ChatBotAdHocQuestion question)
    {
        if (question.Options.Count == 0)
        {
            throw new BusinessException(ChatBotErrorCodes.IntakeFlowInvalid)
                .WithData("reason", "ChoiceRequiresOptions");
        }

        return new ChatBotQuestionCardDraft
        {
            Prompt = prompt,
            AllowCustomAnswer = question.AllowCustomAnswer,
            CorrelationKey = question.CorrelationKey,
            Replies = question.Options
        };
    }

    private static (string Yes, string No) YesNoLabels(string? culture)
    {
        var value = culture ?? string.Empty;
        if (value.StartsWith("fa", StringComparison.OrdinalIgnoreCase))
        {
            return ("بله", "خیر");
        }

        if (value.StartsWith("ar", StringComparison.OrdinalIgnoreCase))
        {
            return ("نعم", "لا");
        }

        if (value.StartsWith("es", StringComparison.OrdinalIgnoreCase))
        {
            return ("Sí", "No");
        }

        return ("Yes", "No");
    }

    private static ChatBotQuestionResume ReadYesNo(string? selected)
    {
        if (string.Equals(selected, YesValue, StringComparison.OrdinalIgnoreCase))
        {
            return new ChatBotQuestionResume { Accepted = true, Text = selected };
        }

        if (string.Equals(selected, NoValue, StringComparison.OrdinalIgnoreCase))
        {
            return new ChatBotQuestionResume { Declined = true, Text = selected };
        }

        return new ChatBotQuestionResume();
    }
}

public enum ChatBotQuestionKind
{
    FreeText = 0,
    Choice = 1,
    YesNo = 2
}

public sealed class ChatBotAdHocQuestion
{
    public ChatBotQuestionKind Kind { get; init; }

    public string Prompt { get; init; } = string.Empty;

    public string Culture { get; init; } = string.Empty;

    public string? CorrelationKey { get; init; }

    public bool AllowCustomAnswer { get; init; }

    public IReadOnlyList<ChatBotQuestionOption> Options { get; init; } = Array.Empty<ChatBotQuestionOption>();
}

public sealed class ChatBotQuestionOption
{
    public ChatBotQuestionOption(string value, string label)
    {
        Value = value;
        Label = label;
    }

    public string Value { get; }

    public string Label { get; }
}

public sealed class ChatBotQuestionCardDraft
{
    public string Prompt { get; init; } = string.Empty;

    public bool AllowCustomAnswer { get; init; }

    public string? CorrelationKey { get; init; }

    public IReadOnlyList<ChatBotQuestionOption> Replies { get; init; } = Array.Empty<ChatBotQuestionOption>();
}

public sealed class ChatBotQuestionResume
{
    public bool Accepted { get; init; }

    public bool Declined { get; init; }

    public string? Text { get; init; }
}
