using SufiChain.SufiPlatform.SufiWorks.LiveChat.Inboxes;

namespace SufiChain.SufiPlatform.SufiWorks.LiveChat.Inboxes;

/// <summary>
/// Resolves an inbox to its effective policy without exposing internals or keys.
/// Used by the widget/public boundary and the handoff orchestrator.
/// </summary>
public interface ILiveChatInboxResolver
{
    /// <summary>Resolve by the opaque embed token presented by the widget.</summary>
    Task<LiveChatInboxPolicy?> FindByEmbedTokenAsync(string embedToken, CancellationToken cancellationToken = default);

    /// <summary>Resolve by inbox id.</summary>
    Task<LiveChatInboxPolicy?> FindByIdAsync(Guid inboxId, CancellationToken cancellationToken = default);
}
