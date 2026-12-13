using SufiChain.SufiPlatform.Features;
using SufiChain.SufiPlatform.SufiAI.Hooshvare;
using SufiChain.SufiPlatform.SufiAI.Hooshvare.Features;
using Volo.Abp;
using Volo.Abp.Domain.Services;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Usage;

/// <summary>
/// One plan check and one Chat AI ledger for every agent-kind entry.
/// The host admin turns <see cref="SufiAiHooshvaresFeatures.Agents"/> on per tenant.
/// No edition seeds it on.
/// </summary>
public interface IChatAgentTurnEntitlement
{
    Task EnsureAgentInPlanAsync(CancellationToken cancellationToken = default);

    Task EnsureQuotaAsync(Guid sessionId, CancellationToken cancellationToken = default);

    Task RecordCompletedTurnAsync(
        Guid sessionId,
        int? inputTokens,
        int? outputTokens,
        int? totalTokens,
        string? providerName,
        string? workspaceName,
        CancellationToken cancellationToken = default);
}

/// <summary>
/// The inbox gate records the turn. Nested runtime calls under this scope must not record again.
/// </summary>
public static class ChatAgentTurnRecording
{
    private static readonly AsyncLocal<int> Depth = new();

    public static bool CallerRecords => Depth.Value > 0;

    public static IDisposable SuppressInner()
    {
        Depth.Value++;
        return new Scope();
    }

    private sealed class Scope : IDisposable
    {
        public void Dispose()
        {
            Depth.Value = Math.Max(0, Depth.Value - 1);
        }
    }
}

public class ChatAgentTurnEntitlement : DomainService, IChatAgentTurnEntitlement
{
    private readonly IFeatureChecker _featureChecker;
    private readonly IChatUsageGuard _usageGuard;

    public ChatAgentTurnEntitlement(IFeatureChecker featureChecker, IChatUsageGuard usageGuard)
    {
        _featureChecker = featureChecker;
        _usageGuard = usageGuard;
    }

    public virtual async Task EnsureAgentInPlanAsync(CancellationToken cancellationToken = default)
    {
        if (await _featureChecker.IsEnabledAsync(SufiAiHooshvaresFeatures.Agents))
        {
            return;
        }

        throw new SufiChain.SufiPlatform.BusinessException(AIHooshvareErrorCodes.AgentNotInPlan)
            .WithData("Feature", SufiAiHooshvaresFeatures.Agents);
    }

    public virtual async Task EnsureQuotaAsync(Guid sessionId, CancellationToken cancellationToken = default)
    {
        var usage = await _usageGuard.CheckCanInvokeAiAsync(sessionId, ChatAiOperationKind.Hooshvare, cancellationToken);
        if (usage.IsAllowed)
        {
            return;
        }

        throw new SufiChain.SufiPlatform.BusinessException(usage.LocalizationKey ?? ChatErrorCodes.AiTokenLimitExceeded);
    }

    public virtual async Task RecordCompletedTurnAsync(
        Guid sessionId,
        int? inputTokens,
        int? outputTokens,
        int? totalTokens,
        string? providerName,
        string? workspaceName,
        CancellationToken cancellationToken = default)
    {
        var reservationId = await _usageGuard.ReserveCompletedAiUsageAsync(
            sessionId,
            ChatAiOperationKind.Hooshvare,
            cancellationToken);
        await _usageGuard.RecordAiUsageAsync(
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
}
