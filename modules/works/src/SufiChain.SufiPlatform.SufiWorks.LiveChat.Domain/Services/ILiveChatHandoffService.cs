using SufiChain.SufiPlatform.SufiWorks.LiveChat.Handoff;
using SufiChain.SufiPlatform.SufiWorks.LiveChat.Sessions;

namespace SufiChain.SufiPlatform.SufiWorks.LiveChat.Services;

/// <summary>
/// Unified operator-facing handoff facade. Each method enforces the relevant
/// <c>LiveChatInboxConfig</c> policy gate, then delegates the guarded
/// transition + audit + ETO emission to <c>LiveChatHandoffManager</c>.
/// Application services call only this interface (plus the orchestrator seam).
/// </summary>
public interface ILiveChatHandoffService
{
    Task<LiveChatSessionProfile> ClaimAsync(Guid sessionProfileId, Guid? actorUserId = null, CancellationToken cancellationToken = default);

    Task<LiveChatSessionProfile> TransferToOperatorAsync(Guid sessionProfileId, Guid operatorUserId, Guid? actorUserId = null, CancellationToken cancellationToken = default);

    Task<LiveChatSessionProfile> TakeOverAsync(Guid sessionProfileId, Guid? actorUserId = null, CancellationToken cancellationToken = default);

    Task<LiveChatSessionProfile> TransferToAiAsync(Guid sessionProfileId, Guid? workspaceId = null, Guid? actorUserId = null, CancellationToken cancellationToken = default);

    Task<LiveChatSessionProfile> ReturnToWaitingAsync(Guid sessionProfileId, LiveChatHandoffReason reason, Guid? actorUserId = null, CancellationToken cancellationToken = default);

    Task<LiveChatSessionProfile> CloseAsync(Guid sessionProfileId, Guid? actorUserId = null, CancellationToken cancellationToken = default);
}
