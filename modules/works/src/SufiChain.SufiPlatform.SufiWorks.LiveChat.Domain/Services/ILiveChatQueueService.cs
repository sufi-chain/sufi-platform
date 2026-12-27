using SufiChain.SufiPlatform.SufiWorks.LiveChat.Sessions;

namespace SufiChain.SufiPlatform.SufiWorks.LiveChat.Services;

/// <summary>
/// Derived queue over <see cref="LiveChatSessionProfile"/> rows. Owns no table.
/// </summary>
public interface ILiveChatQueueService
{
    /// <summary>Waiting sessions (HandoffMode == Waiting), oldest first. Marks sessions older than <paramref name="waitWarnMinutes"/> as <see cref="LiveChatQueueItem.IsAwaitingWarning"/>.</summary>
    Task<List<LiveChatQueueItem>> GetWaitingAsync(
        Guid? inboxId = null,
        int waitWarnMinutes = LiveChatConsts.DefaultQueueWaitWarnMinutes,
        int maxResultCount = 100,
        CancellationToken cancellationToken = default);

    /// <summary>Sessions currently assigned to <paramref name="operatorUserId"/> (active queue).</summary>
    Task<List<LiveChatQueueItem>> GetMyActiveAsync(Guid operatorUserId, int maxResultCount = 100, CancellationToken cancellationToken = default, Guid? inboxId = null);

    /// <summary>Sessions assigned to any of the given operators (team active queue).</summary>
    Task<List<LiveChatQueueItem>> GetTeamActiveAsync(IReadOnlyCollection<Guid> operatorUserIds, int maxResultCount = 200, CancellationToken cancellationToken = default);

    /// <summary>Sessions currently handed to AI.</summary>
    Task<List<LiveChatQueueItem>> GetAiActiveAsync(Guid? inboxId = null, int maxResultCount = 100, CancellationToken cancellationToken = default);
}
