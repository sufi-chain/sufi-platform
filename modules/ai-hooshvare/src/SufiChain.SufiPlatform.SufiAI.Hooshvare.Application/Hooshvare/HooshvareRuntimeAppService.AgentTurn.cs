using System.Diagnostics;
using Microsoft.Extensions.Logging;
using SufiChain.SufiPlatform.SufiAI;
using SufiChain.SufiPlatform.SufiAI.Hooshvare.Agents;
using SufiChain.SufiPlatform.SufiAI.Hooshvare.Features;
using SufiChain.SufiPlatform.SufiAI.MCP.Execution;
using SufiChain.SufiPlatform.SufiAI.Workspaces;
using SufiChain.SufiPlatform.SufiCom.Chat;
using Volo.Abp;

namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;

public partial class HooshvareRuntimeAppService
{
    public virtual async Task<HooshvareRuntimeResultDto> CompleteAgentTurnAsync(
        ChatAgentDirectTurnRequestDto input,
        CancellationToken cancellationToken = default)
    {
        var toolNames = input.SuppressMcpTools
            ? new List<string>()
            : (input.McpToolNames ?? new List<string>())
                .Where(name => !string.IsNullOrWhiteSpace(name))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();
        var useTools = toolNames.Count > 0;
        var workspace = await LazyServiceProvider
            .LazyGetRequiredService<IHooshvareWorkspaceResolver>()
            .ResolveAsync(Guid.Empty, cancellationToken);
        await LazyServiceProvider
            .LazyGetRequiredService<IWorkspaceGuardrailService>()
            .EnsureCanExecuteAsync(workspace.WorkspaceId, cancellationToken);

        var selection = new AIModelRouteSelection
        {
            ModelConfigurationId = input.ModelConfigurationId,
            RequiresToolCalling = useTools
        };
        WorkspaceRuntimeConfiguration runtimeConfiguration;
        try
        {
            runtimeConfiguration = await WorkspaceRuntimeConfigurationResolver.ResolveAsync(
                workspace.WorkspaceId,
                AICapabilityType.ChatCompletion,
                selection,
                cancellationToken);
            WorkspaceRuntimeConfigurationResolver.EnsureReady(runtimeConfiguration, useTools);
        }
        catch (BusinessException exception) when (
            useTools &&
            (exception.Code == AIErrorCodes.McpWorkspaceNotReady ||
             exception.Code == AIErrorCodes.McpProviderNotSupported))
        {
            throw new SufiChain.SufiPlatform.BusinessException(ChatErrorCodes.AgentNeedsToolCallingModel);
        }

        var request = new SufiAIChatRequest
        {
            WorkspaceName = workspace.WorkspaceName,
            ModelConfigurationId = input.ModelConfigurationId,
            ReasoningEffort = input.ReasoningEffort,
            SystemPrompt = input.SystemText?.Trim() ?? string.Empty,
            Messages = (input.ConversationHistory ?? new List<HooshvareChatMessageDto>())
                .Select(message => new SufiAIChatMessage
                {
                    Role = string.IsNullOrWhiteSpace(message.Role) ? SufiAIChatRoles.User : message.Role,
                    Content = message.Content ?? string.Empty
                })
                .ToList()
        };
        request.Messages.Add(new SufiAIChatMessage
        {
            Role = SufiAIChatRoles.User,
            Content = input.Message ?? string.Empty
        });

        var orchestration = new HooshvareOrchestrationResult
        {
            Request = request,
            WorkspaceBinding = workspace,
            RuntimeConfiguration = runtimeConfiguration,
            UsedMcp = useTools,
            BufferMcpStreamingResponse = false,
            AllowedMcpToolNames = toolNames
        };
        AgentTurnGovernance.Apply(
            orchestration,
            null,
            await FeatureChecker.GetOrNullAsync(SufiAiHooshvaresFeatures.AgentAccessCeiling));
        try
        {
            orchestration.LiveAgentRunId = await LazyServiceProvider
                .LazyGetRequiredService<LiveAgentRunCoordinator>()
                .BeginAsync(ProductAgentKeys.Chat, input.SessionId, input.Message, cancellationToken);
        }
        catch (BusinessException exception) when (exception.Code == AIHooshvareErrorCodes.AgentNotInPlan)
        {
        }
        catch (Exception exception)
        {
            Logger.LogWarning(exception, "Live agent run was not opened for desk turn. SessionId={SessionId}", input.SessionId);
        }

        var stopwatch = Stopwatch.StartNew();
        using var progressScope = input.ProgressTurnId is Guid progressTurnId && CurrentUser.Id is Guid userId
            ? LazyServiceProvider.LazyGetRequiredService<IHooshvareTurnProgressAccessor>()
                .BeginTurn(progressTurnId, userId, CurrentUser.TenantId)
            : null;
        SufiAIChatResponse response;
        try
        {
            response = useTools
                ? await CompleteWithMcpToolsAsync(orchestration, input.SessionId, cancellationToken)
                : await ChatService.CompleteAsync(request, cancellationToken);
        }
        catch
        {
            try { await LazyServiceProvider.LazyGetRequiredService<LiveAgentRunCoordinator>().AbandonAsync(orchestration.LiveAgentRunId, cancellationToken); } catch { }
            throw;
        }
        stopwatch.Stop();

        if (input.SessionId is Guid sessionId)
        {
            try
            {
                await LazyServiceProvider
                    .LazyGetRequiredService<IHooshvareContextUsageAppService>()
                    .RecordDeskTurnAsync(new RecordDeskContextTurnInput
                    {
                        SessionId = sessionId,
                        Model = response.ModelId,
                        InputTokens = response.Usage.InputTokens,
                        OutputTokens = response.Usage.OutputTokens,
                        TotalTokens = response.Usage.TotalTokens,
                        UsedMcp = useTools,
                        DurationMs = stopwatch.ElapsedMilliseconds,
                        FinishReason = response.FinishReason
                    });
            }
            catch (Exception exception)
            {
                Logger.LogWarning(exception, "Desk context usage was not recorded. SessionId={SessionId}", sessionId);
            }
        }

        await AuditLogger.LogDirectTurnAsync(
            workspace,
            input.SessionId,
            request,
            response,
            useTools,
            cancellationToken);

        return new HooshvareRuntimeResultDto
        {
            Message = response.Content ?? string.Empty,
            WorkspaceName = workspace.WorkspaceName,
            WorkspaceId = workspace.WorkspaceId,
            SessionId = input.SessionId,
            Model = response.ModelId,
            ModelConfigurationId = runtimeConfiguration.ModelConfigurationId,
            TotalTokens = response.Usage.TotalTokens,
            InputTokens = response.Usage.InputTokens,
            OutputTokens = response.Usage.OutputTokens,
            UsedMcp = HooshvareToolSession.IsTracing ? HooshvareToolSession.RanAny() : useTools,
            FinishReason = response.FinishReason
        };
    }

    internal static Dictionary<string, object?> DecisionMetadata(
        HooshvareOrchestrationResult orchestration,
        Dictionary<string, object?>? metadata)
    {
        metadata ??= new Dictionary<string, object?>();
        var userText = HooshvareToolSession.UserText;
        if (string.IsNullOrWhiteSpace(userText))
        {
            userText = orchestration.Request?.Messages?
                .LastOrDefault(message => string.Equals(message.Role, SufiAIChatRoles.User, StringComparison.OrdinalIgnoreCase))
                ?.Content;
        }

        McpDecisionContext.Apply(
            metadata,
            userText,
            HooshvareToolSession.AgentProfileId,
            ChatAgentDeskScope.ProjectId);
        return metadata;
    }
}
