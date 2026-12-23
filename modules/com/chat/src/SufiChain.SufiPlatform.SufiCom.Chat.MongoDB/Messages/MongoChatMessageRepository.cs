using MongoDB.Driver.Linq;
using SufiChain.SufiPlatform.SufiCom.Chat.MongoDB;
using Volo.Abp.Domain.Repositories.MongoDB;
using Volo.Abp.MongoDB;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Messages;

public class MongoChatMessageRepository : MongoDbRepository<ChatMongoDbContext, ChatMessage, Guid>, IChatMessageRepository
{
    public MongoChatMessageRepository(IMongoDbContextProvider<ChatMongoDbContext> dbContextProvider)
        : base(dbContextProvider)
    {
    }

    public virtual async Task<ChatMessage?> FindByConnectorExternalMessageAsync(
        Guid sessionId,
        string connectorName,
        string externalMessageId,
        CancellationToken cancellationToken = default)
    {
        return await FindFirstMatchAsync(
            (await GetQueryableAsync())
                .Where(x => x.SessionId == sessionId)
                .OrderByDescending(x => x.CreationTime)
                .ThenByDescending(x => x.Id),
            message =>
            {
                var metadata = message.GetConnectorMetadata();
                return metadata != null
                    && string.Equals(
                        metadata.ConnectorName,
                        connectorName,
                        StringComparison.OrdinalIgnoreCase)
                    && string.Equals(
                        metadata.ExternalMessageId,
                        externalMessageId,
                        StringComparison.Ordinal);
            },
            cancellationToken);
    }

    public virtual async Task<List<ChatMessage>> GetListBySessionAsync(
        Guid sessionId,
        bool includeInternal = false,
        int skipCount = 0,
        int maxResultCount = 50,
        CancellationToken cancellationToken = default)
    {
        var messages = await (await GetQueryableAsync())
            .Where(x => x.SessionId == sessionId)
            .WhereIf(!includeInternal, x => !x.IsInternal)
            .OrderByDescending(x => x.CreationTime)
            .ThenByDescending(x => x.Id)
            .Skip(skipCount)
            .Take(maxResultCount)
            .ToListAsync(GetCancellationToken(cancellationToken));

        messages.Reverse();
        return messages;
    }

    public virtual async Task<bool> SessionReferencesFileAsync(
        Guid sessionId,
        Guid fileId,
        CancellationToken cancellationToken = default)
    {
        return await (await GetQueryableAsync())
            .AnyAsync(
                x => x.SessionId == sessionId && x.AttachmentFileIds.Contains(fileId),
                GetCancellationToken(cancellationToken));
    }

    public virtual async Task<long> GetCountBySessionAsync(
        Guid sessionId,
        bool includeInternal = false,
        CancellationToken cancellationToken = default)
    {
        return await (await GetQueryableAsync())
            .Where(x => x.SessionId == sessionId)
            .WhereIf(!includeInternal, x => !x.IsInternal)
            .LongCountAsync(GetCancellationToken(cancellationToken));
    }

    public virtual async Task<List<ChatMessage>> GetListByAssistantOperationAsync(
        Guid operationId,
        CancellationToken cancellationToken = default)
    {
        return await (await GetQueryableAsync())
            .Where(x => x.AssistantOperationId == operationId)
            .OrderBy(x => x.AssistantPartIndex)
            .ThenBy(x => x.Id)
            .ToListAsync(GetCancellationToken(cancellationToken));
    }

    public virtual async Task<bool> HasAssistantReplyAfterAsync(
        Guid sessionId,
        DateTime sentAt,
        CancellationToken cancellationToken = default)
    {
        return await (await GetQueryableAsync())
            .AnyAsync(
                x => x.SessionId == sessionId
                     && !x.IsInternal
                     && x.SenderKind == ChatMessageSenderKind.Assistant
                     && x.CreationTime >= sentAt,
                GetCancellationToken(cancellationToken));
    }

    private async Task<ChatMessage?> FindFirstMatchAsync(
        IQueryable<ChatMessage> query,
        Func<ChatMessage, bool> match,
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
}
