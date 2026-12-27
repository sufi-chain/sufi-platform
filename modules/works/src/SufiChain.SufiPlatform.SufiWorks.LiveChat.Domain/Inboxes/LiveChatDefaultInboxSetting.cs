namespace SufiChain.SufiPlatform.SufiWorks.LiveChat.Inboxes;

/// <summary>
/// Tokenless /support/chat and the public launcher open one inbox: the value of
/// <c>SufiWorks.LiveChat.DefaultInboxId</c>. They do not choose among other inboxes.
/// </summary>
public static class LiveChatDefaultInboxSetting
{
    public static Guid? Parse(string? raw) =>
        Guid.TryParse(raw, out var inboxId) && inboxId != Guid.Empty ? inboxId : null;
}
