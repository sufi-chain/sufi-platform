namespace SufiChain.SufiPlatform.SufiWorks.LiveChat.Inboxes;

/// <summary>
/// How a new LiveChat session enters the handoff flow for an inbox.
/// </summary>
public enum LiveChatInitialHandoffMode
{
    /// <summary>New sessions wait in the operator queue.</summary>
    StartWithQueue = 0,

    /// <summary>New sessions are handed to AI immediately (requires inbox AI enabled).</summary>
    StartWithAi = 1,

    /// <summary>New sessions are assigned to a specific operator/agent.</summary>
    StartWithAgent = 2
}
