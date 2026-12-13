using Microsoft.AspNetCore.Components;
using SufiChain.SufiPlatform.SufiCom.Chat.Messages;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Blazor.Public.Components;

public partial class ChatQuestionCardView
{
    private bool Sending { get; set; }

    private string CustomText { get; set; } = string.Empty;

    [Parameter]
    public ChatQuestionCardDto? Card { get; set; }

    [Parameter]
    public EventCallback<AnswerChatQuestionCardInput> OnAnswer { get; set; }

    private Task ChooseAsync(string value)
    {
        return SubmitAsync(new AnswerChatQuestionCardInput
        {
            MessageId = Card?.MessageId ?? Guid.Empty,
            SelectedReplyValue = value
        });
    }

    private Task SendCustomAsync()
    {
        return SubmitAsync(new AnswerChatQuestionCardInput
        {
            MessageId = Card?.MessageId ?? Guid.Empty,
            CustomText = CustomText
        });
    }

    private async Task SubmitAsync(AnswerChatQuestionCardInput input)
    {
        if (Sending || Card == null || Card.IsAnswered || input.MessageId == Guid.Empty || !OnAnswer.HasDelegate)
        {
            return;
        }

        Sending = true;
        try
        {
            await OnAnswer.InvokeAsync(input);
        }
        finally
        {
            Sending = false;
        }
    }
}
