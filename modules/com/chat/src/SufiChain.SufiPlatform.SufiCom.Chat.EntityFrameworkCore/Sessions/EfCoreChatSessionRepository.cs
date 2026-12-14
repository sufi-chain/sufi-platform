using Microsoft.EntityFrameworkCore;
using SufiChain.SufiPlatform.SufiCom.Chat.EntityFrameworkCore;
using SufiChain.SufiPlatform.SufiCom.Chat.Participants;
using Volo.Abp.Data;
using Volo.Abp.Domain.Repositories.EntityFrameworkCore;
using Volo.Abp.EntityFrameworkCore;
using Volo.Abp.MultiTenancy;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Sessions;

public class EfCoreChatSessionRepository : EfCoreRepository<ISufiComChatDbContext, ChatSession, Guid>, IChatSessionRepository
{
    public EfCoreChatSessionRepository(IDbContextProvider<ISufiComChatDbContext> dbContextProvider)
        : base(dbContextProvider)
    {
    }

    public virtual async Task<ChatSession?> FindDirectSessionByUserPairAsync(
        Guid? tenantId,
        Guid userId,
        Guid otherUserId,
        CancellationToken cancellationToken = default)
    {
        var dbContext = await GetDbContextAsync();

        var sessionIds = await dbContext.Participants
            .Where(x => x.TenantId == tenantId && x.UserId == userId && x.LeftAt == null)
            .Select(x => x.SessionId)
            .ToListAsync(GetCancellationToken(cancellationToken));

        if (sessionIds.Count == 0)
        {
            return null;
        }

        var otherSessionIds = await dbContext.Participants
            .Where(x => x.TenantId == tenantId && x.UserId == otherUserId && x.LeftAt == null && sessionIds.Contains(x.SessionId))
            .Select(x => x.SessionId)
            .ToListAsync(GetCancellationToken(cancellationToken));

        if (otherSessionIds.Count == 0)
        {
            return null;
        }

        return await (await GetDbSetAsync())
            .Where(x => x.TenantId == tenantId && x.ConversationKind == ConversationKind.Direct && otherSessionIds.Contains(x.Id))
            .OrderByDescending(x => x.LastMessageTime ?? x.CreationTime)
            .FirstOrDefaultAsync(GetCancellationToken(cancellationToken));
    }

    public virtual async Task<List<ChatSession>> GetSessionsForParticipantAsync(
        Guid? tenantId,
        Guid? userId = null,
        string? anonymousVisitorId = null,
        ChatSessionStatus? status = null,
        ConversationKind? conversationKind = null,
        AccessMode? accessMode = null,
        Guid? assistantId = null,
        ChatSessionOrigin? origin = null,
        bool? externalOrchestration = null,
        int skipCount = 0,
        int maxResultCount = 10,
        CancellationToken cancellationToken = default)
    {
        var dbContext = await GetDbContextAsync();
        var sessionIdsQuery = dbContext.Participants
            .Where(x => x.TenantId == tenantId && x.LeftAt == null)
            .WhereIf(userId.HasValue, x => x.UserId == userId)
            .WhereIf(!anonymousVisitorId.IsNullOrWhiteSpace(), x => x.AnonymousVisitorId == anonymousVisitorId)
            .Select(x => x.SessionId);

        var candidates = await (await GetDbSetAsync())
            .Where(x => x.TenantId == tenantId && sessionIdsQuery.Contains(x.Id))
            .WhereIf(status.HasValue, session => session.Status == status)
            .WhereIf(conversationKind.HasValue, session => session.ConversationKind == conversationKind)
            .WhereIf(accessMode.HasValue, session => session.AccessMode == accessMode)
            .OrderByDescending(x => x.LastMessageTime ?? x.CreationTime)
            .Take(CandidateWindow(skipCount, maxResultCount))
            .ToListAsync(GetCancellationToken(cancellationToken));

        return candidates
            .Where(session => !assistantId.HasValue || session.GetAssistantId() == assistantId)
            .Where(session => !origin.HasValue || session.GetOrigin() == origin)
            .Where(session => !externalOrchestration.HasValue ||
                              session.IsExternallyOrchestrated() == externalOrchestration)
            .Skip(skipCount)
            .Take(maxResultCount)
            .ToList();
    }

    public virtual async Task<List<ChatSession>> GetSessionsOwnedByUserAsync(
        Guid? tenantId,
        Guid userId,
        ChatSessionStatus? status = null,
        ConversationKind? conversationKind = null,
        AccessMode? accessMode = null,
        Guid? assistantId = null,
        ChatSessionOrigin? origin = null,
        bool? externalOrchestration = null,
        int skipCount = 0,
        int maxResultCount = 10,
        CancellationToken cancellationToken = default)
    {
        var candidates = await (await GetDbSetAsync())
            .Where(session => session.TenantId == tenantId && session.CreatorId == userId)
            .WhereIf(status.HasValue, session => session.Status == status)
            .WhereIf(conversationKind.HasValue, session => session.ConversationKind == conversationKind)
            .WhereIf(accessMode.HasValue, session => session.AccessMode == accessMode)
            .OrderByDescending(session => session.LastMessageTime ?? session.CreationTime)
            .Take(CandidateWindow(skipCount, maxResultCount))
            .ToListAsync(GetCancellationToken(cancellationToken));

        return candidates
            .Where(session => !assistantId.HasValue || session.GetAssistantId() == assistantId)
            .Where(session => !origin.HasValue || session.GetOrigin() == origin)
            .Where(session => !externalOrchestration.HasValue ||
                              session.IsExternallyOrchestrated() == externalOrchestration)
            .Skip(skipCount)
            .Take(maxResultCount)
            .ToList();
    }

    public virtual async Task<ChatSession?> FindByConnectorExternalThreadAsync(
        Guid? tenantId,
        string connectorName,
        string externalThreadId,
        CancellationToken cancellationToken = default)
    {
        var candidates = await (await GetDbSetAsync())
            .Where(x => x.TenantId == tenantId)
            .OrderByDescending(x => x.LastMessageTime ?? x.CreationTime)
            .ToListAsync(GetCancellationToken(cancellationToken));

        return candidates.FirstOrDefault(session =>
        {
            var metadata = session.GetConnectorMetadata();
            return metadata != null
                   && string.Equals(metadata.ConnectorName, connectorName, StringComparison.OrdinalIgnoreCase)
                   && string.Equals(metadata.ExternalThreadId, externalThreadId, StringComparison.Ordinal);
        });
    }

    public virtual async Task<ChatSession?> FindEmailSessionByReferenceAsync(
        string connectorName,
        IReadOnlyCollection<string> lookupIds,
        CancellationToken cancellationToken = default)
    {
        using (DataFilter.Disable<IMultiTenant>())
        {
            var candidates = await (await GetDbSetAsync())
                .OrderByDescending(x => x.LastMessageTime ?? x.CreationTime)
                .ToListAsync(GetCancellationToken(cancellationToken));
            return candidates.FirstOrDefault(session => session.MatchesEmailReference(connectorName, lookupIds));
        }
    }

    public virtual async Task<ChatSession?> FindTelegramSessionAsync(
        Guid? tenantId,
        Guid contactId,
        string? telegramUserId,
        CancellationToken cancellationToken = default)
    {
        var candidates = await (await GetDbSetAsync())
            .Where(x => x.TenantId == tenantId)
            .OrderByDescending(x => x.LastMessageTime ?? x.CreationTime)
            .ToListAsync(GetCancellationToken(cancellationToken));

        return candidates.FirstOrDefault(session => TelegramSessionMatch.IsMatch(session, contactId, telegramUserId));
    }

    public virtual async Task<ChatSession?> FindByConnectorConnectionAndThreadAsync(
        Guid? tenantId,
        string connectorName,
        Guid connectionId,
        string externalThreadId,
        CancellationToken cancellationToken = default)
    {
        var candidates = await (await GetDbSetAsync())
            .Where(x => x.TenantId == tenantId)
            .OrderByDescending(x => x.LastMessageTime ?? x.CreationTime)
            .ToListAsync(GetCancellationToken(cancellationToken));

        return candidates.FirstOrDefault(session =>
        {
            var metadata = session.GetConnectorMetadata();
            return metadata != null
                   && string.Equals(metadata.ConnectorName, connectorName, StringComparison.OrdinalIgnoreCase)
                   && metadata.ConnectionId == connectionId
                   && string.Equals(metadata.ExternalThreadId, externalThreadId, StringComparison.Ordinal);
        });
    }

    /// <summary>
    /// Newest rows only. Extra-property filters run in memory after this window.
    /// </summary>
    private static int CandidateWindow(int skipCount, int maxResultCount)
    {
        var skip = Math.Max(skipCount, 0);
        var take = maxResultCount <= 0 ? 1 : maxResultCount;
        var window = skip + take;
        return window <= 0 ? 1 : Math.Min(window, 200);
    }
}
