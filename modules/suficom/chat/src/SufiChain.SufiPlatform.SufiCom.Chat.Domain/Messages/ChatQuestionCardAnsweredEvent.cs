namespace SufiChain.SufiPlatform.SufiCom.Chat.Messages;

/// <summary>
/// Local event. The Chat Agent resumes the paused run from the answer. Chat renders the card.
/// </summary>
public class ChatQuestionCardAnsweredEvent
{
    public Guid MessageId { get; set; }

    public Guid SessionId { get; set; }

    public Guid? TenantId { get; set; }

    public string? SelectedReplyValue { get; set; }

    public string? AnswerText { get; set; }
}
