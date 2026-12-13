using Microsoft.Extensions.Logging;
using SufiChain.SufiPlatform.SufiAI.Hooshvare.Agents;
using SufiChain.SufiPlatform.SufiCom.Chat.Usage;
using Volo.Abp;

namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;

public partial class HooshvareRuntimeAppService
{
    protected virtual async Task OpenLiveRunAsync(
        HooshvareDefinition definition,
        HooshvareOrchestrationResult orchestration,
        Guid? sessionId,
        string? message,
        CancellationToken cancellationToken)
    {
        // Memory bookkeeping must not replace the provider result. A missing coordinator
        // or a failed insert stays in the log. Cancellation still stops the turn.
        try
        {
            orchestration.LiveAgentRunId = await LazyServiceProvider
                .LazyGetRequiredService<LiveAgentRunCoordinator>()
                .BeginAsync(definition.Key, sessionId, message, cancellationToken);
        }
        catch (BusinessException exception) when (exception.Code == AIHooshvareErrorCodes.AgentNotInPlan)
        {
            return;
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception exception)
        {
            Logger.LogWarning(exception, "Live agent run was not opened. HooshvareId={HooshvareId}", definition.Id);
        }
    }

    protected virtual async Task EnsureAgentTurnAsync(
        HooshvareDefinition definition,
        Guid? sessionId,
        CancellationToken cancellationToken)
    {
        if (definition.Kind != HooshvareKind.Agent)
        {
            return;
        }

        var entitlement = LazyServiceProvider.LazyGetRequiredService<IChatAgentTurnEntitlement>();
        await entitlement.EnsureAgentInPlanAsync(cancellationToken);
        await entitlement.EnsureQuotaAsync(sessionId ?? Guid.Empty, cancellationToken);
    }

    protected virtual async Task RecordAgentTurnAsync(
        HooshvareDefinition definition,
        Guid? sessionId,
        HooshvareRuntimeResultDto result,
        CancellationToken cancellationToken)
    {
        if (definition.Kind != HooshvareKind.Agent || ChatAgentTurnRecording.CallerRecords)
        {
            return;
        }

        await LazyServiceProvider.LazyGetRequiredService<IChatAgentTurnEntitlement>().RecordCompletedTurnAsync(
            sessionId ?? Guid.Empty,
            result.InputTokens,
            result.OutputTokens,
            result.TotalTokens,
            result.Model,
            result.WorkspaceName,
            cancellationToken);
    }

    protected virtual async Task RememberLiveTurnAsync(
        HooshvareDefinition definition,
        HooshvareOrchestrationResult orchestration,
        Guid? sessionId,
        string? userMessage,
        string? assistantMessage,
        string? metadataJson,
        CancellationToken cancellationToken)
    {
        try
        {
            var coordinator = LazyServiceProvider.LazyGetRequiredService<LiveAgentRunCoordinator>();
            await coordinator.FinishAsync(orchestration.LiveAgentRunId, assistantMessage, cancellationToken);
            await coordinator.RecordTurnAsync(new LiveAgentTurn
            {
                HooshvareKey = definition.Key,
                SessionId = sessionId,
                UserMessage = userMessage,
                AssistantMessage = assistantMessage,
                MetadataJson = metadataJson,
                WorkspaceName = orchestration.WorkspaceBinding.WorkspaceName,
                RunId = orchestration.LiveAgentRunId
            }, cancellationToken);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception exception)
        {
            Logger.LogWarning(exception, "Live agent memory was not recorded. HooshvareId={HooshvareId}", definition.Id);
        }
    }

    protected virtual async Task AbandonLiveRunAsync(HooshvareOrchestrationResult orchestration)
    {
        if (orchestration.LiveAgentRunId is null)
        {
            return;
        }

        try
        {
            await LazyServiceProvider
                .LazyGetRequiredService<LiveAgentRunCoordinator>()
                .AbandonAsync(orchestration.LiveAgentRunId);
        }
        catch (Exception exception)
        {
            Logger.LogWarning(exception, "Live agent run {RunId} was not abandoned.", orchestration.LiveAgentRunId);
        }
    }
}
