namespace SufiChain.SufiPlatform.SufiCom.Chat.Realtime;

/// <summary>
/// Ephemeral typing notice for one chat session. It is not stored.
/// </summary>
public class ChatTypingDto
{
    public Guid SessionId { get; set; }

    public bool IsTyping { get; set; }
}
