using SufiChain.SufiPlatform.SufiCom.Chat.Sessions;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Blazor.Public;

public static class ChatSessionUiAvatar
{
    public static bool UsesIconAvatar(ChatSessionListDto session) =>
        session.ConversationKind is ConversationKind.Assistant
            or ConversationKind.Group
            or ConversationKind.Support
            or ConversationKind.Email;

    public static string GetIconName(ChatSessionListDto session) => session.ConversationKind switch
    {
        ConversationKind.Assistant => "sparkles",
        ConversationKind.Group => "users",
        ConversationKind.Support => "headphones",
        ConversationKind.Email => "mail",
        _ => "user"
    };

    public static string GetCssVariant(ChatSessionListDto session) => session.ConversationKind switch
    {
        ConversationKind.Assistant => "assistant",
        ConversationKind.Group => "group",
        ConversationKind.Support => "support",
        ConversationKind.Email => "email",
        _ => "user"
    };

    public static string GetInitials(ChatSessionListDto session, Func<string, string> localize) =>
        GetInitialsFromName(ChatSessionUiTitle.GetTitle(session, localize));

    public static string GetInitials(string? title) =>
        GetInitialsFromName(title);

    public static string GetInitialsFromName(string? name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return "?";
        }

        var parts = name.Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length >= 2)
        {
            return $"{parts[0][0]}{parts[1][0]}".ToUpperInvariant();
        }

        return name.Length >= 2
            ? name[..2].ToUpperInvariant()
            : name.ToUpperInvariant();
    }
}
