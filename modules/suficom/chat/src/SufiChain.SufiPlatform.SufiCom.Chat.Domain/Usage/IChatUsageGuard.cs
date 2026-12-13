using System;
using System.Threading;
using System.Threading.Tasks;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Usage;

public interface IChatUsageGuard
{
    Task<ChatUsageCheckResult> CheckCanStartSessionAsync(ChatStartSessionContext context, CancellationToken ct = default);

    Task<ChatUsageCheckResult> CheckCanSendMessageAsync(Guid sessionId, ChatMessageSenderKind sender, CancellationToken ct = default);

    Task<ChatUsageCheckResult> CheckCanSendMessageAsync(ChatSendMessageContext context, CancellationToken ct = default);

    Task<ChatUsageCheckResult> CheckCanAttachFileAsync(
        Guid sessionId,
        int additionalAttachmentCount,
        long additionalBytes,
        AccessMode accessMode,
        CancellationToken ct = default);

    Task RecordMessageSentAsync(
        Guid sessionId,
        ChatMessageSenderKind sender,
        int attachmentCount = 0,
        long attachmentBytes = 0,
        CancellationToken ct = default,
        bool joinAmbientUnitOfWork = false);

    /// <summary>
    /// Counts one assistant part. The charge row and the quota increment commit together.
    /// A retry of the same operation and part does not count again.
    /// </summary>
    Task RecordAssistantPartOnceAsync(
        Guid operationId,
        int partIndex,
        Guid sessionId,
        ChatMessageSenderKind sender,
        CancellationToken ct = default);

    Task<ChatUsageCheckResult> CheckCanEnterAiHandoffAsync(Guid sessionId, ChatAiOperationContext context, CancellationToken ct = default);

    Task<ChatUsageCheckResult> CheckCanInvokeAiAsync(Guid sessionId, ChatAiOperationKind operation, CancellationToken ct = default);

    Task<Guid> ReserveAiUsageAsync(Guid sessionId, ChatAiOperationKind operation, CancellationToken ct = default);

    /// <summary>
    /// Reserves a model call that already succeeded. The daily token cap does not reject it.
    /// The tokens still count, and the next turn is blocked once the cap is used.
    /// </summary>
    Task<Guid> ReserveCompletedAiUsageAsync(Guid sessionId, ChatAiOperationKind operation, CancellationToken ct = default);

    Task RecordAiUsageAsync(Guid reservationId, ChatAiUsageRecord record, CancellationToken ct = default);

    Task ReleaseAiReservationAsync(Guid reservationId, CancellationToken ct = default);
}
