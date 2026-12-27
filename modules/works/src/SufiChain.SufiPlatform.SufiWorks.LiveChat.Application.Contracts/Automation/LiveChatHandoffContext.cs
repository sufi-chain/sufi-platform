using SufiChain.SufiPlatform.SufiWorks;
using SufiChain.SufiPlatform.SufiWorks.LiveChat.Inboxes;

namespace SufiChain.SufiPlatform.SufiWorks.LiveChat.Automation;

/// <summary>
/// Snapshot passed to the handoff orchestrator when a session is created. Contains only
/// what the strategy needs to decide the initial handoff mode, so the orchestrator never
/// receives the full aggregate.
/// </summary>
public class LiveChatHandoffContext
{
    public Guid SessionProfileId { get; set; }
    public Guid ChatSessionId { get; set; }
    public Guid InboxId { get; set; }
    public Guid ProjectId { get; set; }
    public Guid? TenantId { get; set; }
    public bool IsAnonymous { get; set; }
    public string? VisitorDisplayName { get; set; }

    /// <summary>Effective inbox policy resolved by <c>ILiveChatInboxResolver</c>.</summary>
    public required LiveChatInboxPolicy Inbox { get; set; }
}
