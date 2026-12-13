using Microsoft.EntityFrameworkCore;
using SufiChain.SufiPlatform.SufiCom.Chat.EntityFrameworkCore;
using Volo.Abp.Domain.Repositories.EntityFrameworkCore;
using Volo.Abp.EntityFrameworkCore;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Messages;

public class EfCoreSufiComChatMessageRepository : EfCoreRepository<ISufiComChatDbContext, ChatMessage, Guid>, IChatMessageRepository
{
    public EfCoreSufiComChatMessageRepository(IDbContextProvider<ISufiComChatDbContext> dbContextProvider)
        : base(dbContextProvider)
    {
    }

    public virtual async Task<ChatMessage?> FindByConnectorExternalMessageAsync(
        Guid sessionId,
        string connectorName,
        string externalMessageId,
        CancellationToken cancellationToken = default)
    {
        var messages = await (await GetDbSetAsync())
            .Where(x => x.SessionId == sessionId)
            .OrderByDescending(x => x.CreationTime)
            .ThenByDescending(x => x.Id)
            .ToListAsync(GetCancellationToken(cancellationToken));

        return messages.FirstOrDefault(message =>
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
        });
    }

    public virtual async Task<List<ChatMessage>> GetListBySessionAsync(
        Guid sessionId,
        bool includeInternal = false,
        int skipCount = 0,
        int maxResultCount = 50,
        CancellationToken cancellationToken = default)
    {
        var messages = await (await GetDbSetAsync())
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
        // AttachmentFileIds is a comma-separated string. Selecting that column keeps the
        // tenant and soft-delete filters. A collection Contains does not translate on the converter.
        var lists = await (await GetDbSetAsync())
            .Where(x => x.SessionId == sessionId)
            .Select(x => x.AttachmentFileIds)
            .ToListAsync(GetCancellationToken(cancellationToken));
        return lists.Any(ids => ids.Contains(fileId));
    }

    public virtual async Task<long> GetCountBySessionAsync(
        Guid sessionId,
        bool includeInternal = false,
        CancellationToken cancellationToken = default)
    {
        return await (await GetDbSetAsync())
            .Where(x => x.SessionId == sessionId)
            .WhereIf(!includeInternal, x => !x.IsInternal)
            .LongCountAsync(GetCancellationToken(cancellationToken));
    }

    public virtual async Task<List<ChatMessage>> GetListByAssistantOperationAsync(
        Guid operationId,
        CancellationToken cancellationToken = default)
    {
        var dbContext = await GetDbContextAsync();
        var previousTimeout = dbContext.Database.GetCommandTimeout();
        dbContext.Database.SetCommandTimeout(AssistantOperationLookup.CommandTimeoutSeconds);
        try
        {
            return await AssistantOperationLookup
                .Apply(await GetDbSetAsync(), operationId)
                .ToListAsync(GetCancellationToken(cancellationToken));
        }
        finally
        {
            dbContext.Database.SetCommandTimeout(previousTimeout);
        }
    }
}
