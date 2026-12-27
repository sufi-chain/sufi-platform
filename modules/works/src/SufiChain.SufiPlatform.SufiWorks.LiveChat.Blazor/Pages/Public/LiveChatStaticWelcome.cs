using SufiChain.SufiPlatform.SufiCom.Chat.Messages;

namespace SufiChain.SufiPlatform.SufiWorks.LiveChat.Blazor.Pages.Public;

/// <summary>
/// Static inbox welcome. It is display-only: nothing is posted, so a reconnect
/// shows the same text again without a second send. A transcript that already
/// contains the text (the AI opening, for example) suppresses it.
/// </summary>
public static class LiveChatStaticWelcome
{
    public static string? VisibleText(string? welcome, IEnumerable<ChatMessageDto>? messages)
    {
        if (string.IsNullOrWhiteSpace(welcome))
        {
            return null;
        }

        var text = welcome.Trim();
        if (messages != null &&
            messages.Any(message => string.Equals(message.Body?.Trim(), text, StringComparison.Ordinal)))
        {
            return null;
        }

        return text;
    }
}
