using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Volo.Abp.Domain.Repositories;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Sessions;

public interface IChatSessionRepository : IRepository<ChatSession, Guid>
{
    Task<ChatSession?> FindDirectSessionByUserPairAsync(
        Guid? tenantId,
        Guid userId,
        Guid otherUserId,
        CancellationToken cancellationToken = default);

    Task<List<ChatSession>> GetSessionsForParticipantAsync(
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
        CancellationToken cancellationToken = default);

    Task<ChatSession?> FindByConnectorExternalThreadAsync(
        Guid? tenantId,
        string connectorName,
        string externalThreadId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Email reply lookup across tenants. Matches the thread id or a stored outbound Message-Id.
    /// </summary>
    Task<ChatSession?> FindEmailSessionByReferenceAsync(
        string connectorName,
        IReadOnlyCollection<string> lookupIds,
        CancellationToken cancellationToken = default);

    Task<List<ChatSession>> GetSessionsOwnedByUserAsync(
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
        CancellationToken cancellationToken = default);

    Task<int> CountSessionsOwnedByUserAsync(
        Guid? tenantId,
        Guid userId,
        ChatSessionStatus? status = null,
        ConversationKind? conversationKind = null,
        AccessMode? accessMode = null,
        Guid? assistantId = null,
        ChatSessionOrigin? origin = null,
        bool? externalOrchestration = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Finds a session by connector name, connection id, and external thread id.
    /// Used by multi-account channels (e.g. Telegram user phones) where two connections
    /// may share the same external thread id. Single-account channels (Email) should use
    /// <see cref="FindByConnectorExternalThreadAsync"/> instead.
    /// </summary>
    /// <summary>
    /// Latest Telegram session for this contact, or for this Telegram user id when the contact is not linked.
    /// </summary>
    Task<ChatSession?> FindTelegramSessionAsync(
        Guid? tenantId,
        Guid contactId,
        string? telegramUserId,
        CancellationToken cancellationToken = default);

    Task<ChatSession?> FindByConnectorConnectionAndThreadAsync(
        Guid? tenantId,
        string connectorName,
        Guid connectionId,
        string externalThreadId,
        CancellationToken cancellationToken = default);
}
