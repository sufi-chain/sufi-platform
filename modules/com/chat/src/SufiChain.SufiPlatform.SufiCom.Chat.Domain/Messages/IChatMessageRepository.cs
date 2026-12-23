using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Volo.Abp.Domain.Repositories;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Messages;

public interface IChatMessageRepository : IRepository<ChatMessage, Guid>
{
    Task<ChatMessage?> FindByConnectorExternalMessageAsync(
        Guid sessionId,
        string connectorName,
        string externalMessageId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Returns one page of a session, starting at the newest message.
    /// <paramref name="skipCount"/> skips messages already loaded from that newest end (load-earlier).
    /// The page is ordered oldest to newest for display.
    /// </summary>
    Task<List<ChatMessage>> GetListBySessionAsync(
        Guid sessionId,
        bool includeInternal = false,
        int skipCount = 0,
        int maxResultCount = 50,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// True when any message in the session lists <paramref name="fileId"/>.
    /// Does not load message bodies.
    /// </summary>
    Task<bool> SessionReferencesFileAsync(
        Guid sessionId,
        Guid fileId,
        CancellationToken cancellationToken = default);

    Task<long> GetCountBySessionAsync(
        Guid sessionId,
        bool includeInternal = false,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Every part of one assistant turn, oldest part first. Not limited to the recent page.
    /// </summary>
    Task<List<ChatMessage>> GetListByAssistantOperationAsync(
        Guid operationId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// True when the session already has an assistant reply at or after <paramref name="sentAt"/>.
    /// </summary>
    Task<bool> HasAssistantReplyAfterAsync(
        Guid sessionId,
        DateTime sentAt,
        CancellationToken cancellationToken = default);
}
