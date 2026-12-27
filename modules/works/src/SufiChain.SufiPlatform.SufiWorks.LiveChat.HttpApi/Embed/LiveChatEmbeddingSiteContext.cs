using SufiChain.SufiPlatform.SufiWorks.LiveChat.Inboxes;

namespace SufiChain.SufiPlatform.SufiWorks.LiveChat;

/// <summary>
/// Request or circuit scope that holds the embedding site captured by the middleware.
/// </summary>
public class LiveChatEmbeddingSiteContext : ILiveChatEmbeddingSite
{
    public bool IsCaptured { get; private set; }

    public string? Origin { get; private set; }

    public string? RequestHostOrigin { get; private set; }

    public string? ConsoleHostOrigin { get; private set; }

    public void Capture(string? origin, string? requestHostOrigin, string? consoleHostOrigin)
    {
        IsCaptured = true;
        Origin = origin;
        RequestHostOrigin = requestHostOrigin;
        ConsoleHostOrigin = consoleHostOrigin;
    }
}
