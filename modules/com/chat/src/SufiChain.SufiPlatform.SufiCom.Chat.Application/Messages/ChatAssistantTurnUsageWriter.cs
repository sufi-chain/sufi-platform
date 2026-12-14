using Microsoft.Extensions.Logging;
using SufiChain.SufiPlatform.SufiCom.Chat.Usage;
using SufiChain.SufiPlatform.SufiCom.Chat;
using Volo.Abp.DependencyInjection;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Application.Messages;

/// <summary>
/// Chat usage analytics counts <see cref="ChatAiUsageReservation"/> rows. Operator suggest-reply
/// already reserves; assistant turns did not, so a completed reply left the dashboard at zero.
/// A recording failure must not fail the user-visible reply.
/// </summary>
public class ChatAssistantTurnUsageWriter : ITransientDependency
{
    protected IChatUsageGuard UsageGuard { get; }
    protected ILogger<ChatAssistantTurnUsageWriter> Logger { get; }

    public ChatAssistantTurnUsageWriter(
        IChatUsageGuard usageGuard,
        ILogger<ChatAssistantTurnUsageWriter> logger)
    {
        UsageGuard = usageGuard;
        Logger = logger;
    }

    public virtual Task TryRecordAutoReplyAsync(
        Guid sessionId,
        int? inputTokens,
        int? outputTokens,
        int? totalTokens,
        string? providerName,
        string? workspaceName,
        CancellationToken cancellationToken = default)
    {
        return TryRecordAsync(
            sessionId,
            ChatAiOperationKind.AutoReply,
            inputTokens,
            outputTokens,
            totalTokens,
            providerName,
            workspaceName,
            cancellationToken);
    }

    /// <summary>
    /// Agent turns share the Chat AI ledger. <see cref="ChatAiOperationKind.Hooshvare"/> is the
    /// existing operation; there is no second quota.
    /// </summary>
    public virtual Task TryRecordAgentTurnAsync(
        Guid sessionId,
        int? inputTokens,
        int? outputTokens,
        int? totalTokens,
        string? providerName,
        string? workspaceName,
        CancellationToken cancellationToken = default)
    {
        return TryRecordAsync(
            sessionId,
            ChatAiOperationKind.Hooshvare,
            inputTokens,
            outputTokens,
            totalTokens,
            providerName,
            workspaceName,
            cancellationToken);
    }

    protected virtual async Task TryRecordAsync(
        Guid sessionId,
        ChatAiOperationKind operation,
        int? inputTokens,
        int? outputTokens,
        int? totalTokens,
        string? providerName,
        string? workspaceName,
        CancellationToken cancellationToken)
    {
        Guid reservationId;
        try
        {
            reservationId = await UsageGuard.ReserveCompletedAiUsageAsync(
                sessionId,
                operation,
                cancellationToken);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            // A completed AutoReply must still land on the ledger. Retry once so a
            // transient reserve failure does not silently drop the turn (same idea as
            // ReserveCompletedAiUsageAsync recording after the daily cap).
            Logger.LogWarning(
                exception,
                "Chat assistant usage reserve failed; retrying completed-turn insert. SessionId={SessionId}",
                sessionId);
            try
            {
                reservationId = await UsageGuard.ReserveCompletedAiUsageAsync(
                    sessionId,
                    operation,
                    cancellationToken);
            }
            catch (Exception retryException) when (retryException is not OperationCanceledException)
            {
                Logger.LogWarning(
                    retryException,
                    "Chat assistant usage was not reserved. SessionId={SessionId}",
                    sessionId);
                return;
            }
        }

        try
        {
            await UsageGuard.RecordAiUsageAsync(
                reservationId,
                new ChatAiUsageRecord
                {
                    PromptTokens = inputTokens ?? 0,
                    CompletionTokens = outputTokens ?? 0,
                    TotalTokens = totalTokens ?? (inputTokens ?? 0) + (outputTokens ?? 0),
                    ProviderName = providerName,
                    WorkspaceName = workspaceName
                },
                cancellationToken);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            Logger.LogWarning(
                exception,
                "Chat assistant usage was not recorded. SessionId={SessionId}",
                sessionId);
        }
    }
}
