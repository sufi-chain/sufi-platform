using SufiChain.SufiPlatform.SufiWorks.LiveChat.Sessions;
using Volo.Abp.Domain.Repositories;

namespace SufiChain.SufiPlatform.SufiWorks.LiveChat.Repositories;

public interface ILiveChatSessionProfileRepository : IRepository<LiveChatSessionProfile, Guid>
{
    /// <summary>Lookup by the Chat-owned session id (unique per profile).</summary>
    Task<LiveChatSessionProfile?> FindByChatSessionIdAsync(Guid chatSessionId, bool includeDetails = false, CancellationToken cancellationToken = default);

    /// <summary>Waiting sessions ordered by queue time (oldest first).</summary>
    Task<List<LiveChatSessionProfile>> GetWaitingQueueAsync(
        Guid? inboxId = null,
        Guid? operatorUserId = null,
        int maxResultCount = 100,
        CancellationToken cancellationToken = default);

   /// <summary>Sessions currently owned by an operator (active queue).</summary>
   Task<List<LiveChatSessionProfile>> GetActiveByOperatorAsync(Guid operatorUserId, int maxResultCount = 100, CancellationToken cancellationToken = default, Guid? inboxId = null);

   /// <summary>Sessions currently handed to AI.</summary>
   Task<List<LiveChatSessionProfile>> GetAiActiveAsync(Guid? inboxId = null, int maxResultCount = 100, CancellationToken cancellationToken = default);

   Task<long> GetCountByInboxAsync(Guid inboxId, CancellationToken cancellationToken = default);

    /// <summary>Closed sessions, newest close first.</summary>
    Task<List<LiveChatSessionProfile>> GetClosedAsync(
        Guid? inboxId = null,
        int maxResultCount = 50,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Open sessions (ClosedAt == null) whose last activity is older than the supplied
    /// cutoffs. Waiting sessions idle past <paramref name="waitingCutoffUtc"/> and active
    /// (Operator/AI) sessions idle past <paramref name="activeCutoffUtc"/> are returned
    /// oldest-first. A <see cref="DateTime.MaxValue"/> cutoff matches everything (used by
    /// admin bulk-close). Sessions with null <c>LastActivityAt</c> fall back to
    /// <c>CreationTime</c> so legacy rows are never stranded.
    /// </summary>
    Task<List<LiveChatSessionProfile>> GetStaleSessionsAsync(
        DateTime waitingCutoffUtc,
        DateTime activeCutoffUtc,
        int maxResultCount = 200,
        CancellationToken cancellationToken = default);
}
