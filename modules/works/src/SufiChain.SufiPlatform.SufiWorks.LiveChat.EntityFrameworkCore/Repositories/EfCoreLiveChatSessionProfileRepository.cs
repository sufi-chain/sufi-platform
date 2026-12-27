using Microsoft.EntityFrameworkCore;
using SufiChain.SufiPlatform.SufiWorks.LiveChat.EntityFrameworkCore;
using SufiChain.SufiPlatform.SufiWorks.LiveChat.Handoff;
using SufiChain.SufiPlatform.SufiWorks.LiveChat.Repositories;
using SufiChain.SufiPlatform.SufiWorks.LiveChat.Sessions;
using Volo.Abp.Domain.Repositories.EntityFrameworkCore;
using Volo.Abp.EntityFrameworkCore;

namespace SufiChain.SufiPlatform.SufiWorks.LiveChat.EntityFrameworkCore.Repositories;

public class EfCoreLiveChatSessionProfileRepository :
    EfCoreRepository<ILiveChatDbContext, LiveChatSessionProfile, Guid>,
    ILiveChatSessionProfileRepository
{
    public EfCoreLiveChatSessionProfileRepository(IDbContextProvider<ILiveChatDbContext> dbContextProvider)
        : base(dbContextProvider)
    {
    }

    public virtual async Task<LiveChatSessionProfile?> FindByChatSessionIdAsync(
        Guid chatSessionId,
        bool includeDetails = false,
        CancellationToken cancellationToken = default)
    {
        var query = await GetQueryableAsync();
        if (includeDetails)
        {
            query = query.Include(x => x.HandoffAudits);
        }

        return await query
            .FirstOrDefaultAsync(x => x.ChatSessionId == chatSessionId, GetCancellationToken(cancellationToken));
    }

    public virtual async Task<List<LiveChatSessionProfile>> GetWaitingQueueAsync(
        Guid? inboxId = null,
        Guid? operatorUserId = null,
        int maxResultCount = 100,
        CancellationToken cancellationToken = default)
    {
        var query = (await GetQueryableAsync())
            .Where(x => x.HandoffMode == HandoffMode.Waiting && x.ClosedAt == null);

        if (inboxId.HasValue)
        {
            query = query.Where(x => x.InboxId == inboxId.Value);
        }

        if (operatorUserId.HasValue)
        {
            query = query.Where(x => x.AssignedOperatorId == operatorUserId.Value);
        }

        return await query
            .OrderBy(x => x.QueuedAt)
            .Take(maxResultCount)
            .ToListAsync(GetCancellationToken(cancellationToken));
    }

    public virtual async Task<List<LiveChatSessionProfile>> GetActiveByOperatorAsync(
        Guid operatorUserId,
        int maxResultCount = 100,
        CancellationToken cancellationToken = default,
        Guid? inboxId = null)
    {
        return await LiveChatMyActiveFilter.Apply(await GetQueryableAsync(), operatorUserId, inboxId)
            .OrderByDescending(x => x.LastHandoffAt)
            .Take(maxResultCount)
            .ToListAsync(GetCancellationToken(cancellationToken));
    }

    public virtual async Task<List<LiveChatSessionProfile>> GetClosedAsync(
        Guid? inboxId = null,
        int maxResultCount = 50,
        CancellationToken cancellationToken = default)
    {
        var query = (await GetQueryableAsync())
            .Where(x => x.ClosedAt != null);

        if (inboxId.HasValue)
        {
            query = query.Where(x => x.InboxId == inboxId.Value);
        }

        return await query
            .OrderByDescending(x => x.ClosedAt)
            .Take(maxResultCount)
            .ToListAsync(GetCancellationToken(cancellationToken));
    }

    public virtual async Task<List<LiveChatSessionProfile>> GetAiActiveAsync(
        Guid? inboxId = null,
        int maxResultCount = 100,
        CancellationToken cancellationToken = default)
    {
        var query = (await GetQueryableAsync())
            .Where(x => x.HandoffMode == HandoffMode.Ai && x.ClosedAt == null);

        if (inboxId.HasValue)
        {
            query = query.Where(x => x.InboxId == inboxId.Value);
        }

        return await query
            .OrderByDescending(x => x.LastHandoffAt)
            .Take(maxResultCount)
            .ToListAsync(GetCancellationToken(cancellationToken));
    }

   public virtual async Task<long> GetCountByInboxAsync(
       Guid inboxId,
       CancellationToken cancellationToken = default)
   {
       return await (await GetQueryableAsync())
           .LongCountAsync(x => x.InboxId == inboxId, GetCancellationToken(cancellationToken));
   }

    public virtual async Task<List<LiveChatSessionProfile>> GetStaleSessionsAsync(
        DateTime waitingCutoffUtc,
        DateTime activeCutoffUtc,
        int maxResultCount = 200,
        CancellationToken cancellationToken = default)
    {
        // Fall back to CreationTime when LastActivityAt is null (legacy rows created
        // before the field existed) so they are never stranded beyond a cutoff.
        return await (await GetQueryableAsync())
            .Where(x => x.ClosedAt == null)
            .Where(x =>
                (x.HandoffMode == HandoffMode.Waiting && (x.LastActivityAt ?? x.CreationTime) < waitingCutoffUtc)
                || (x.HandoffMode != HandoffMode.Waiting && (x.LastActivityAt ?? x.CreationTime) < activeCutoffUtc))
            .OrderBy(x => x.LastActivityAt ?? x.CreationTime)
            .Take(maxResultCount)
            .ToListAsync(GetCancellationToken(cancellationToken));
    }
}
