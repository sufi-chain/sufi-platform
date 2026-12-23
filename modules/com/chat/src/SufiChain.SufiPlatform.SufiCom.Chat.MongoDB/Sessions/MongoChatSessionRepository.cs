using MongoDB.Driver;
using MongoDB.Driver.Linq;
using SufiChain.SufiPlatform.SufiCom.Chat.MongoDB;
using Volo.Abp.Data;
using Volo.Abp.Domain.Repositories.MongoDB;
using Volo.Abp.MongoDB;
using Volo.Abp.MultiTenancy;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Sessions;

public class MongoChatSessionRepository : MongoDbRepository<ChatMongoDbContext, ChatSession, Guid>, IChatSessionRepository
{
    public MongoChatSessionRepository(IMongoDbContextProvider<ChatMongoDbContext> dbContextProvider)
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

        var sessionIds = await dbContext.Participants.AsQueryable()
            .Where(x => x.TenantId == tenantId && x.UserId == userId && x.LeftAt == null)
            .Select(x => x.SessionId)
            .ToListAsync(GetCancellationToken(cancellationToken));

        if (sessionIds.Count == 0)
        {
            return null;
        }

        var otherSessionIds = await dbContext.Participants.AsQueryable()
            .Where(x => x.TenantId == tenantId && x.UserId == otherUserId && x.LeftAt == null && sessionIds.Contains(x.SessionId))
            .Select(x => x.SessionId)
            .ToListAsync(GetCancellationToken(cancellationToken));

        if (otherSessionIds.Count == 0)
        {
            return null;
        }

        return await (await GetQueryableAsync())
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
        if (!userId.HasValue && anonymousVisitorId.IsNullOrWhiteSpace())
        {
            return new List<ChatSession>();
        }

        var dbContext = await GetDbContextAsync();
        var participantQuery = dbContext.Participants.AsQueryable()
            .Where(x => x.TenantId == tenantId && x.LeftAt == null);

        if (userId.HasValue)
        {
            participantQuery = participantQuery.Where(x => x.UserId == userId);
        }

        if (!anonymousVisitorId.IsNullOrWhiteSpace())
        {
            participantQuery = participantQuery.Where(x => x.AnonymousVisitorId == anonymousVisitorId);
        }

        var sessionIds = await participantQuery
            .Select(x => x.SessionId)
            .ToListAsync(GetCancellationToken(cancellationToken));

        if (sessionIds.Count == 0)
        {
            return new List<ChatSession>();
        }

        var query = (await GetQueryableAsync())
            .Where(x => x.TenantId == tenantId && sessionIds.Contains(x.Id));

        if (status.HasValue)
        {
            query = query.Where(session => session.Status == status);
        }

        if (conversationKind.HasValue)
        {
            query = query.Where(session => session.ConversationKind == conversationKind);
        }

        if (accessMode.HasValue)
        {
            query = query.Where(session => session.AccessMode == accessMode);
        }

        var candidates = await query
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
        var query = (await GetQueryableAsync())
            .Where(session => session.TenantId == tenantId && session.CreatorId == userId);

        if (status.HasValue)
        {
            query = query.Where(session => session.Status == status);
        }

        if (conversationKind.HasValue)
        {
            query = query.Where(session => session.ConversationKind == conversationKind);
        }

        if (accessMode.HasValue)
        {
            query = query.Where(session => session.AccessMode == accessMode);
        }

        var candidates = await query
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

    public virtual async Task<int> CountSessionsOwnedByUserAsync(
        Guid? tenantId,
        Guid userId,
        ChatSessionStatus? status = null,
        ConversationKind? conversationKind = null,
        AccessMode? accessMode = null,
        Guid? assistantId = null,
        ChatSessionOrigin? origin = null,
        bool? externalOrchestration = null,
        CancellationToken cancellationToken = default)
    {
        const int pageSize = 200;
        var skip = 0;
        var count = 0;
        while (true)
        {
            var query = (await GetQueryableAsync())
                .Where(session => session.TenantId == tenantId && session.CreatorId == userId);

            if (status.HasValue)
            {
                query = query.Where(session => session.Status == status);
            }

            if (conversationKind.HasValue)
            {
                query = query.Where(session => session.ConversationKind == conversationKind);
            }

            if (accessMode.HasValue)
            {
                query = query.Where(session => session.AccessMode == accessMode);
            }

            var page = await query
                .OrderByDescending(session => session.LastMessageTime ?? session.CreationTime)
                .ThenByDescending(session => session.Id)
                .Skip(skip)
                .Take(pageSize)
                .ToListAsync(GetCancellationToken(cancellationToken));

            count += page.Count(session =>
                (!assistantId.HasValue || session.GetAssistantId() == assistantId) &&
                (!origin.HasValue || session.GetOrigin() == origin) &&
                (!externalOrchestration.HasValue || session.IsExternallyOrchestrated() == externalOrchestration));

            if (page.Count < pageSize)
            {
                return count;
            }

            skip += pageSize;
        }
    }

    public virtual async Task<ChatSession?> FindByConnectorExternalThreadAsync(
        Guid? tenantId,
        string connectorName,
        string externalThreadId,
        CancellationToken cancellationToken = default)
    {
        return await FindFirstMatchAsync(
            (await GetQueryableAsync())
                .Where(x => x.TenantId == tenantId)
                .OrderByDescending(x => x.LastMessageTime ?? x.CreationTime),
            session =>
            {
                var metadata = session.GetConnectorMetadata();
                return metadata != null
                       && string.Equals(metadata.ConnectorName, connectorName, StringComparison.OrdinalIgnoreCase)
                       && string.Equals(metadata.ExternalThreadId, externalThreadId, StringComparison.Ordinal);
            },
            cancellationToken);
    }

    public virtual async Task<ChatSession?> FindEmailSessionByReferenceAsync(
        string connectorName,
        IReadOnlyCollection<string> lookupIds,
        CancellationToken cancellationToken = default)
    {
        using (DataFilter.Disable<IMultiTenant>())
        {
            return await FindFirstMatchAsync(
                (await GetQueryableAsync())
                    .OrderByDescending(x => x.LastMessageTime ?? x.CreationTime),
                session => session.MatchesEmailReference(connectorName, lookupIds),
                cancellationToken);
        }
    }

    public virtual async Task<ChatSession?> FindTelegramSessionAsync(
        Guid? tenantId,
        Guid contactId,
        string? telegramUserId,
        CancellationToken cancellationToken = default)
    {
        return await FindFirstMatchAsync(
            (await GetQueryableAsync())
                .Where(x => x.TenantId == tenantId)
                .OrderByDescending(x => x.LastMessageTime ?? x.CreationTime),
            session => TelegramSessionMatch.IsMatch(session, contactId, telegramUserId),
            cancellationToken);
    }

    public virtual async Task<ChatSession?> FindByConnectorConnectionAndThreadAsync(
        Guid? tenantId,
        string connectorName,
        Guid connectionId,
        string externalThreadId,
        CancellationToken cancellationToken = default)
    {
        return await FindFirstMatchAsync(
            (await GetQueryableAsync())
                .Where(x => x.TenantId == tenantId)
                .OrderByDescending(x => x.LastMessageTime ?? x.CreationTime),
            session =>
            {
                var metadata = session.GetConnectorMetadata();
                return metadata != null
                       && string.Equals(metadata.ConnectorName, connectorName, StringComparison.OrdinalIgnoreCase)
                       && metadata.ConnectionId == connectionId
                       && string.Equals(metadata.ExternalThreadId, externalThreadId, StringComparison.Ordinal);
            },
            cancellationToken);
    }

    private async Task<ChatSession?> FindFirstMatchAsync(
        IQueryable<ChatSession> query,
        Func<ChatSession, bool> match,
        CancellationToken cancellationToken)
    {
        const int pageSize = 200;
        var skip = 0;
        while (true)
        {
            var page = await query
                .Skip(skip)
                .Take(pageSize)
                .ToListAsync(GetCancellationToken(cancellationToken));
            var found = page.FirstOrDefault(match);
            if (found != null)
            {
                return found;
            }

            if (page.Count < pageSize)
            {
                return null;
            }

            skip += pageSize;
        }
    }

    private static int CandidateWindow(int skipCount, int maxResultCount)
    {
        var skip = Math.Max(skipCount, 0);
        var take = maxResultCount <= 0 ? 1 : maxResultCount;
        var window = skip + take;
        return window <= 0 ? 1 : Math.Min(window, 200);
    }
}
