namespace SufiChain.SufiPlatform.SufiCom.Chat.Blazor.Public.Components;

public sealed class ChatQuestionCardAnswer
{
    public Guid MessageId { get; set; }

    public string? SelectedReplyValue { get; set; }

    public string? CustomText { get; set; }

    public bool IsCustomAnswer { get; set; }
}
