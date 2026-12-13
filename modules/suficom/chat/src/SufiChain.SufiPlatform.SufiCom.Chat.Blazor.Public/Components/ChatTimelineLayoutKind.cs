namespace SufiChain.SufiPlatform.SufiCom.Chat.Blazor.Public.Components;

public enum ChatTimelineLayoutKind
{
    /// <summary>
    /// Derive peer vs support from <c>Session.ConversationKind</c>.
    /// </summary>
    Auto = 0,
    Peer,
    Support,
    Comment,

    /// <summary>
    /// One person talking to an agent: the prompt is a short note, the reply is a document.
    /// Alignment follows the UI direction.
    /// </summary>
    Assistant
}
