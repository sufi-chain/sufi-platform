namespace SufiChain.SufiPlatform.SufiWorks.LiveChat.Presence;

/// <summary>
/// Operator presence status. Only <see cref="Online"/> counts as available for
/// auto-assignment / queue claim.
/// </summary>
public enum LiveChatOperatorPresenceStatus
{
    Online = 0,
    Away = 1,
    Busy = 2,
    Offline = 3
}
