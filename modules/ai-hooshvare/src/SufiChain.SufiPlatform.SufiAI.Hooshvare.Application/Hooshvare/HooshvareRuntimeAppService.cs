using SufiChain.SufiPlatform.SufiCom.Chat;

using SufiChain.SufiPlatform.SufiCom.Chat.AiUsage;

using SufiChain.SufiPlatform.SufiCom.Chat.Integration;

using SufiChain.SufiPlatform.SufiCom.Chat.Usage;

using SufiChain.SufiPlatform.SufiCom.Chat.Messages;

using SufiChain.SufiPlatform.SufiCom.Chat.Sessions;

using SufiChain.SufiPlatform.SufiAI;

using SufiChain.SufiPlatform.Application.Services;

using SufiChain.SufiPlatform.SufiAI.Workspaces;

using SufiChain.SufiPlatform.SufiAI.MCP.Abstractions;

using Microsoft.Extensions.Logging;

using Microsoft.Extensions.Options;

using Microsoft.SemanticKernel;

using Microsoft.SemanticKernel.ChatCompletion;

using Microsoft.SemanticKernel.Connectors.OpenAI;

using Volo.Abp;

using Volo.Abp.Data;

using Volo.Abp.Uow;

using Volo.Abp.Domain.Repositories;

using SufiChain.SufiPlatform.SufiCom;

using System.Diagnostics;

using System.Text.Json;

using SufiChain.SufiPlatform.Features;

using SufiChain.SufiPlatform.SufiAI.Hooshvare.Agents;

using SufiChain.SufiPlatform.SufiAI.Hooshvare.Features;





namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;



[RequiresFeature(SufiAiHooshvaresFeatures.Enable)]

public partial class HooshvareRuntimeAppService : SufiApplicationService, IHooshvareRuntimeAppService

{

    protected IHooshvareDefinitionRepository Repository { get; }

    protected ISufiAIChatService ChatService { get; }

    protected HooshvareRuntimeOrchestrator RuntimeOrchestrator { get; }

    protected IWorkspaceRuntimeConfigurationResolver WorkspaceRuntimeConfigurationResolver { get; }

    protected IAIToolChatExecutor ToolChatExecutor { get; }

    protected IMCPKernelToolRegistrar ToolRegistrar { get; }

    new ILogger<HooshvareRuntimeAppService> Logger { get; }

    protected IRepository<HooshvareContextSession, Guid> ContextSessionRepository { get; }

    protected IRepository<HooshvareContextTurn, Guid> ContextTurnRepository { get; }

    protected IRepository<HooshvareContextSegment, Guid> ContextSegmentRepository { get; }

    protected IWorkspaceRepository WorkspaceRepository { get; }

    protected HooshvareLlmPayloadAuditLogger AuditLogger { get; }

    protected HooshvareContextOptions ContextOptions { get; }

    protected HooshvareEffectiveConfigurationResolver EffectiveConfigurationResolver { get; }

    protected HooshvareChatSessionTitleService SessionTitleService { get; }

    protected HooshvareAvailabilityChecker AvailabilityChecker { get; }

    protected IHooshvareTurnProgressReporter ProgressReporter { get; }

    protected IHooshvareSessionMemoryStore SessionMemoryStore { get; }

    protected IChatIntegrationService? ChatIntegrationService => LazyServiceProvider.LazyGetService<IChatIntegrationService>();



    public HooshvareRuntimeAppService(

        IHooshvareDefinitionRepository repository,

        ISufiAIChatService chatService,

        HooshvareRuntimeOrchestrator runtimeOrchestrator,

        IWorkspaceRuntimeConfigurationResolver workspaceRuntimeConfigurationResolver,

        IAIToolChatExecutor toolChatExecutor,

        IMCPKernelToolRegistrar toolRegistrar,

        IRepository<HooshvareContextSession, Guid> contextSessionRepository,

        IRepository<HooshvareContextTurn, Guid> contextTurnRepository,

        IRepository<HooshvareContextSegment, Guid> contextSegmentRepository,

        IWorkspaceRepository workspaceRepository,

        HooshvareLlmPayloadAuditLogger auditLogger,

        HooshvareEffectiveConfigurationResolver effectiveConfigurationResolver,

        IOptions<HooshvareContextOptions> contextOptions,

        HooshvareChatSessionTitleService sessionTitleService,

        HooshvareAvailabilityChecker availabilityChecker,

        IHooshvareTurnProgressReporter progressReporter,

        IHooshvareSessionMemoryStore sessionMemoryStore,

        ILogger<HooshvareRuntimeAppService> logger)

    {

        Repository = repository;

        ChatService = chatService;

        RuntimeOrchestrator = runtimeOrchestrator;

        WorkspaceRuntimeConfigurationResolver = workspaceRuntimeConfigurationResolver;

        ToolChatExecutor = toolChatExecutor;

        ToolRegistrar = toolRegistrar;

        ContextSessionRepository = contextSessionRepository;

        ContextTurnRepository = contextTurnRepository;

        ContextSegmentRepository = contextSegmentRepository;

        WorkspaceRepository = workspaceRepository;

        AuditLogger = auditLogger;

        EffectiveConfigurationResolver = effectiveConfigurationResolver;

        ContextOptions = contextOptions.Value;

        SessionTitleService = sessionTitleService;

        AvailabilityChecker = availabilityChecker;

        ProgressReporter = progressReporter;

        SessionMemoryStore = sessionMemoryStore;

        Logger = logger;

        LocalizationResource = typeof(AIHooshvareResource);

    }



    // Persistence must commit before the provider call. A transaction held open
    // across that call locks the shared daily usage row and the next send times out.
    [UnitOfWork(isTransactional:  false)]

    public virtual async Task<HooshvareRuntimeResultDto> SendAsync(

        HooshvareRuntimeRequestDto input,

        CancellationToken cancellationToken = default)

    {

        cancellationToken.ThrowIfCancellationRequested();

        using var progressScope = input.ProgressTurnId is Guid turnId && CurrentUser.Id is Guid userId

            ? LazyServiceProvider.LazyGetRequiredService<IHooshvareTurnProgressAccessor>()

                .BeginTurn(turnId, userId, CurrentUser.TenantId)

            : null;

        var definition = await GetEnabledDefinitionAsync(input.HooshvareId);

        await EnsureAgentTurnAsync(definition, input.SessionId, cancellationToken);

        var effectiveConfiguration = await EffectiveConfigurationResolver.ResolveAsync(definition);

        var persistSession = input.PersistChatSession ?? definition.PersistChatSession;

        Logger.LogDebug(

            "Hooshvare runtime send started. HooshvareId={HooshvareId}, HooshvareKey={HooshvareKey}, Purpose={Purpose}, WorkspaceId={WorkspaceId}, PersistSession={PersistSession}, ExistingSessionId={SessionId}, MessageLength={MessageLength}, HistoryCount={HistoryCount}, HasMetadata={HasMetadata}",

            definition.Id,

            definition.Key,

            definition.Purpose,

            definition.WorkspaceId,

            persistSession,

            input.SessionId,

            input.Message?.Length ?? 0,

            input.ConversationHistory.Count,

            !string.IsNullOrWhiteSpace(input.MetadataJson));



        var sessionId = persistSession

            ? await PersistUserMessageIfRequiredAsync(definition, effectiveConfiguration, input)

            : input.SessionId;

        var contextSession = await EnsureContextSessionAsync(

            definition,

            effectiveConfiguration,

            sessionId,

            input.ModelConfigurationId);

        input.SessionSummary = await ResolveSessionSummaryAsync(

            definition.Id,

            sessionId,

            input.SessionSummary,

            contextSession,

            cancellationToken);



        await ProgressReporter.ReportAsync(new HooshvareTurnProgressDto

        {

            Stage = HooshvareTurnProgressStages.Preparing,

            Status = HooshvareTurnProgressStatuses.Started

        });



        if (!HooshvareWorkingMemoryTurn.TryTrim(input, contextSession.MaxContextTokens, ContextOptions.HardStopPercent))

        {

            throw new BusinessException(AIHooshvareErrorCodes.ContextHardStop);

        }



        var orchestration = await RuntimeOrchestrator.PrepareRequestAsync(definition, input, effectiveConfiguration, cancellationToken);

        AgentTurnGovernance.Apply(

            orchestration,

            definition.GetAgentToolScope(),

            await FeatureChecker.GetOrNullAsync(SufiAiHooshvaresFeatures.AgentAccessCeiling));

        await PersistWorkingMemoryAsync(

            definition.Id,

            sessionId,

            contextSession,

            orchestration,

            cancellationToken);

        await OpenLiveRunAsync(definition, orchestration, sessionId, input.Message, cancellationToken);

        Logger.LogDebug(

            "Hooshvare runtime calling AI chat service. HooshvareId={HooshvareId}, WorkspaceId={WorkspaceId}, WorkspaceName={WorkspaceName}, RequestMessageCount={RequestMessageCount}, UsedRag={UsedRag}, UsedMcp={UsedMcp}",

            definition.Id,

            orchestration.WorkspaceBinding.WorkspaceId,

            orchestration.WorkspaceBinding.WorkspaceName,

            orchestration.Request.Messages.Count,

            orchestration.UsedRag,

            orchestration.UsedMcp);



        await ProgressReporter.ReportAsync(new HooshvareTurnProgressDto

        {

            Stage = HooshvareTurnProgressStages.Preparing,

            Status = HooshvareTurnProgressStatuses.Succeeded

        });



        var stopwatch = Stopwatch.StartNew();

        SufiAIChatResponse response;

        try

        {

            if (!orchestration.UsedMcp)

            {

                await ProgressReporter.ReportAsync(new HooshvareTurnProgressDto

                {

                    Stage = HooshvareTurnProgressStages.WritingReply,

                    Status = HooshvareTurnProgressStatuses.Started

                });

            }



            response = orchestration.UsedMcp

                ? await CompleteWithMcpToolsAsync(orchestration, sessionId, cancellationToken)

                : await ChatService.CompleteAsync(orchestration.Request, cancellationToken);

            response = await LazyServiceProvider.LazyGetRequiredService<HooshvareReplyCheck>()
                .ApplyAsync(orchestration, response, sessionId, cancellationToken);

            stopwatch.Stop();



            await ProgressReporter.ReportAsync(new HooshvareTurnProgressDto

            {

                Stage = HooshvareTurnProgressStages.WritingReply,

                Status = HooshvareTurnProgressStatuses.Succeeded

            });

        }

        catch (Exception exception)

        {

            stopwatch.Stop();

            Logger.LogError(

                exception,

                "Hooshvare runtime AI chat call failed. HooshvareId={HooshvareId}, HooshvareKey={HooshvareKey}, WorkspaceId={WorkspaceId}, WorkspaceName={WorkspaceName}, ModelRequestUsedMcp={UsedMcp}, AllowedMcpTools={AllowedMcpTools}, ElapsedMilliseconds={ElapsedMilliseconds}",

                definition.Id,

                definition.Key,

                orchestration.WorkspaceBinding.WorkspaceId,

                orchestration.WorkspaceBinding.WorkspaceName,

                orchestration.UsedMcp,

                string.Join(",", orchestration.AllowedMcpToolNames),

                stopwatch.ElapsedMilliseconds);

            await AbandonLiveRunAsync(orchestration);

            if (exception is OperationCanceledException)

            {

                throw;

            }

            throw HooshvareProviderErrorSanitizer.Sanitize(exception);

        }

        Logger.LogDebug(

            "Hooshvare runtime AI chat response received. HooshvareId={HooshvareId}, WorkspaceName={WorkspaceName}, Model={Model}, ContentLength={ContentLength}, TotalTokens={TotalTokens}",

            definition.Id,

            orchestration.WorkspaceBinding.WorkspaceName,

            response.ModelId,

            response.Content?.Length ?? 0,

            response.Usage.TotalTokens);



        await AuditLogger.LogAsync(

            definition,

            orchestration.WorkspaceBinding,

            contextSession.Id,

            orchestration.Request,

            response,

            orchestration.UsedRag,

            orchestration.UsedMcp,

            !string.IsNullOrWhiteSpace(input.MetadataJson), webResearch: orchestration.WebResearch);



        var usage = await RecordContextUsageAsync(

            contextSession,

            definition,

            orchestration,

            response.ModelId,

            response.Usage.InputTokens,

            response.Usage.OutputTokens,

            response.Usage.TotalTokens,

            stopwatch.ElapsedMilliseconds,

            HooshvareContextTurnStatuses.FromFinishReason(response.FinishReason),

            HooshvareContextTurnStatuses.ErrorFor(response.FinishReason));



        if (usage.SummarizationRecommended)

        {

            await AutoSummarizeAsync(contextSession, usage);

            usage = await BuildContextUsageAsync(contextSession);

        }



        var result = MapResult(

            definition,

            orchestration.WorkspaceBinding,

            response.Content ?? string.Empty,

            response.ModelId,

            orchestration.RuntimeConfiguration.ModelConfigurationId,

            response.Usage.TotalTokens,

            response.Usage.InputTokens,

            response.Usage.OutputTokens,

            sessionId,

            orchestration.UsedRag,

            orchestration.UsedMcp,

            orchestration.RetrievedChunkCount,

            usage,

            effectiveConfiguration,

            orchestration.ResolvedRagProjectId,

            orchestration.RejectedRagProjectIds,

            orchestration.ResolvedRagWorkspaceName,

            orchestration.Citations,

            orchestration.RagSearch, orchestration.WebResearch);



        result.FinishReason = response.FinishReason;



        if (persistSession && sessionId.HasValue)

        {

            await PersistAssistantMessageAsync(sessionId.Value, response.Content ?? string.Empty, input.MetadataJson, orchestration.WebResearch, input.ProgressTurnId);

            await SessionTitleService.TrySetFromFirstExchangeAsync(

                sessionId.Value,

                input.Message ?? string.Empty,

                response.Content ?? string.Empty,

                ownedSession: false);

        }



        using (ChatAgentTurnRecording.SuppressInner())
        {
            await RememberLiveTurnAsync(definition, orchestration, sessionId, input.Message, response.Content, input.MetadataJson, cancellationToken);
        }

        await RecordAgentTurnAsync(definition, sessionId, result, cancellationToken);

        return result;

    }



    protected virtual async Task<SufiAIChatResponse> CompleteWithMcpToolsAsync(

        HooshvareOrchestrationResult orchestration,

        Guid? sessionId = null,

        CancellationToken cancellationToken = default)

    {

        var workspaceName = orchestration.WorkspaceBinding.WorkspaceName;

        var runtimeConfiguration = await WorkspaceRuntimeConfigurationResolver.ResolveAsync(

            orchestration.WorkspaceBinding.WorkspaceId,

            AICapabilityType.ChatCompletion,

            new AIModelRouteSelection

            {

                ModelConfigurationId = orchestration.Request.ModelConfigurationId,

                AllowedModelConfigurationIds = orchestration.AllowedModelConfigurationIds,

                RequiresToolCalling = true

            });



        AIToolChatExecutionResult executed;

        try

        {

            executed = await ToolChatExecutor.ExecuteAsync(new AIToolChatExecutionRequest

            {

                Configuration = runtimeConfiguration,

                History = BuildMcpChatHistory(orchestration.Request),

                ResponseSchema = orchestration.Request.ResponseSchema,

                ExecutionSettings = new OpenAIPromptExecutionSettings

                {

                    Temperature = orchestration.Request.Temperature,

                    ToolCallBehavior = ToolCallBehavior.AutoInvokeKernelFunctions

                },

                RequiresToolCalling = true,

                BufferStreamingResponse = orchestration.BufferMcpStreamingResponse,

                ConfigureKernelAsync = async (kernel, cancellationToken) =>

                {

                    var agentScope = orchestration.AgentToolScope;

                    await ToolRegistrar.RegisterToolsAsync(

                        kernel,

                        new WorkspaceContext

                        {

                            WorkspaceName = workspaceName,

                            TenantId = CurrentTenant.Id,

                            UserId = CurrentUser.Id,

                            // sufi-chain#384: explicit call identity captured at the turn entry.

                            // sufi-chain#384 slice 6b: the session id travels with it, so the audit row and any

                            // per-user external MCP token are bound to this conversation.

                            CallContext = AgentCallContext.Capture(

                                    CurrentTenant,

                                    LazyServiceProvider.LazyGetRequiredService<Volo.Abp.Security.Claims.ICurrentPrincipalAccessor>(),

                                    sessionId?.ToString("D"))

                                    .WithAgentScope(agentScope),

                            Metadata = DecisionMetadata(
                                orchestration,
                                AgentTurnGovernance.MetadataFor(orchestration.AgentAccessLevel, orchestration.LiveAgentRunId))

                        },

                        orchestration.AllowedMcpToolNames,

                        cancellationToken);

                    kernel.FunctionInvocationFilters.Add(new HooshvareMcpProgressFunctionFilter(ProgressReporter));

                    kernel.AutoFunctionInvocationFilters.Add(new FormCreatorDefinitionTurnFilter());

                }

            }, cancellationToken);

        }

        catch (Exception exception) when (IsSanitizableMcpProviderException(exception))

        {

            Logger.LogWarning(

                exception,

                "MCP provider response could not be processed. WorkspaceId={WorkspaceId}, WorkspaceName={WorkspaceName}, Provider={Provider}, Model={Model}, ApiMode={ApiMode}",

                runtimeConfiguration.Workspace.Id,

                runtimeConfiguration.Workspace.Name,

                runtimeConfiguration.Provider,

                runtimeConfiguration.ModelId,

                runtimeConfiguration.OpenAIApiMode);

            throw new BusinessException(AIHooshvareErrorCodes.McpProviderResponseInvalid)

                .WithData("Provider", runtimeConfiguration.Provider.ToString())

                .WithData("ModelId", runtimeConfiguration.ModelId)

                .WithData("ApiMode", runtimeConfiguration.OpenAIApiMode.ToString());

        }



        if (string.IsNullOrWhiteSpace(executed.Response.Content))

        {

            Logger.LogWarning(

                "MCP provider returned an empty response. WorkspaceId={WorkspaceId}, WorkspaceName={WorkspaceName}, Provider={Provider}, Model={Model}, ApiMode={ApiMode}",

                runtimeConfiguration.Workspace.Id,

                runtimeConfiguration.Workspace.Name,

                runtimeConfiguration.Provider,

                runtimeConfiguration.ModelId,

                runtimeConfiguration.OpenAIApiMode);

            throw new BusinessException(AIHooshvareErrorCodes.McpProviderResponseInvalid)

                .WithData("Provider", runtimeConfiguration.Provider.ToString())

                .WithData("ModelId", runtimeConfiguration.ModelId)

                .WithData("ApiMode", runtimeConfiguration.OpenAIApiMode.ToString());

        }



        return new SufiAIChatResponse

        {

            Content = executed.Response.Content,

            ModelId = executed.Response.ModelId ?? runtimeConfiguration.ModelId,

            FinishReason = executed.FinishReason,

            Usage = executed.Usage

        };

    }



    protected virtual bool IsSanitizableMcpProviderException(Exception exception)

    {

        if (ContainsMcpBusinessOrCancellationException(exception))

        {

            return false;

        }



        // OpenAI-compatible gateways (OpenRouter, free models, etc.) often return 200 with a

        // shape the OpenAI SDK / SK connector cannot parse — e.g. ChatCompletion.get_Refusal()

        // throwing ArgumentOutOfRangeException on empty content parts.

        if (exception is JsonException

            or HttpRequestException

            or InvalidOperationException

            or ArgumentOutOfRangeException

            or ArgumentNullException

            or NullReferenceException)

        {

            return true;

        }



        return string.Equals(exception.GetType().Name, "HttpOperationException", StringComparison.Ordinal)

               || string.Equals(exception.GetType().Name, "ClientResultException", StringComparison.Ordinal)

               || exception.InnerException != null && IsSanitizableMcpProviderException(exception.InnerException);

    }



    protected virtual bool ContainsMcpBusinessOrCancellationException(Exception exception)

    {

        return exception is BusinessException or OperationCanceledException

               || exception.InnerException != null &&

               ContainsMcpBusinessOrCancellationException(exception.InnerException);

    }



    protected virtual ChatHistory BuildMcpChatHistory(SufiAIChatRequest request)

    {

        var chatHistory = new ChatHistory();

        if (!string.IsNullOrWhiteSpace(request.SystemPrompt))

        {

            chatHistory.AddSystemMessage(request.SystemPrompt);

        }



        foreach (var message in request.Messages)

        {

            var role = new AuthorRole(MapChatRole(message.Role));

            if (message.ContentParts.Count == 0)

            {

                chatHistory.AddMessage(role, message.Content);

                continue;

            }

            var items = new ChatMessageContentItemCollection();

            if (!message.ContentParts.Any(part => part.Type == "text") && !string.IsNullOrWhiteSpace(message.Content))

                items.Add(new TextContent(message.Content));

            foreach (var part in message.ContentParts)

            {

                if (part.Type == "text") items.Add(new TextContent(part.Text ?? message.Content));

                else if (part.Type == "image" && !string.IsNullOrWhiteSpace(part.DataUrl))

                    items.Add(new Microsoft.SemanticKernel.ImageContent(part.DataUrl));

                else if (part.Type == "file")

                    throw new BusinessException(AIErrorCodes.PdfNotSupportedByToolTurn)

                        .WithData("FileName", part.FileName ?? string.Empty);

            }

            chatHistory.AddMessage(role, items);

        }



        return chatHistory;

    }



    protected virtual string MapChatRole(string role)

    {

        if (string.Equals(role, SufiAIChatRoles.Assistant, StringComparison.OrdinalIgnoreCase))

        {

            return AuthorRole.Assistant.Label;

        }



        if (string.Equals(role, SufiAIChatRoles.System, StringComparison.OrdinalIgnoreCase))

        {

            return AuthorRole.System.Label;

        }



        return AuthorRole.User.Label;

    }



#if !NETSTANDARD2_0

    [UnitOfWork(isTransactional: false)]

    public virtual async IAsyncEnumerable<HooshvareRuntimeResultDto> StreamAsync(

        HooshvareRuntimeRequestDto input,

        [System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken cancellationToken = default)

    {

        cancellationToken.ThrowIfCancellationRequested();

        using var progressScope = input.ProgressTurnId is Guid turnId && CurrentUser.Id is Guid userId

            ? LazyServiceProvider.LazyGetRequiredService<IHooshvareTurnProgressAccessor>()

                .BeginTurn(turnId, userId, CurrentUser.TenantId)

            : null;

        var definition = await GetEnabledDefinitionAsync(input.HooshvareId);

        await EnsureAgentTurnAsync(definition, input.SessionId, cancellationToken);

        var effectiveConfiguration = await EffectiveConfigurationResolver.ResolveAsync(definition);

        var persistSession = input.PersistChatSession ?? definition.PersistChatSession;

        var sessionId = persistSession

            ? await PersistUserMessageIfRequiredAsync(definition, effectiveConfiguration, input)

            : input.SessionId;

        var contextSession = await EnsureContextSessionAsync(

            definition,

            effectiveConfiguration,

            sessionId,

            input.ModelConfigurationId);

        input.SessionSummary = await ResolveSessionSummaryAsync(

            definition.Id,

            sessionId,

            input.SessionSummary,

            contextSession,

            cancellationToken);

        if (!HooshvareWorkingMemoryTurn.TryTrim(input, contextSession.MaxContextTokens, ContextOptions.HardStopPercent))

        {

            throw new BusinessException(AIHooshvareErrorCodes.ContextHardStop);

        }



        var orchestration = await RuntimeOrchestrator.PrepareRequestAsync(definition, input, effectiveConfiguration, cancellationToken);

        AgentTurnGovernance.Apply(

            orchestration,

            definition.GetAgentToolScope(),

            await FeatureChecker.GetOrNullAsync(SufiAiHooshvaresFeatures.AgentAccessCeiling));

        await PersistWorkingMemoryAsync(

            definition.Id,

            sessionId,

            contextSession,

            orchestration,

            cancellationToken);

        await OpenLiveRunAsync(definition, orchestration, sessionId, input.Message, cancellationToken);

        var stopwatch = Stopwatch.StartNew();



        if (orchestration.UsedMcp)

        {

            // MCP turns complete through the non-streamed tool loop. A streamed tool-call
            // protocol is intentionally not started here; StreamAsync still returns one
            // completed result so the public chat contract stays a single assistant reply.

            SufiAIChatResponse response;

            try

            {

                response = await CompleteWithMcpToolsAsync(orchestration, sessionId, cancellationToken);

                response = await LazyServiceProvider.LazyGetRequiredService<HooshvareReplyCheck>()
                    .ApplyAsync(orchestration, response, sessionId, cancellationToken);

            }

            catch (OperationCanceledException)

            {

                await AbandonLiveRunAsync(orchestration);

                throw;

            }

            catch (Exception exception)

            {

                stopwatch.Stop();

                Logger.LogError(exception, "Hooshvare runtime AI stream failed. HooshvareId={HooshvareId}", definition.Id);

                await AbandonLiveRunAsync(orchestration);

                throw HooshvareProviderErrorSanitizer.Sanitize(exception);

            }

            stopwatch.Stop();



            await AuditLogger.LogAsync(

                definition,

                orchestration.WorkspaceBinding,

                contextSession.Id,

                orchestration.Request,

                response,

                orchestration.UsedRag,

                orchestration.UsedMcp,

                !string.IsNullOrWhiteSpace(input.MetadataJson), webResearch: orchestration.WebResearch);



            var usage = await RecordContextUsageAsync(

                contextSession,

                definition,

                orchestration,

                response.ModelId,

                response.Usage.InputTokens,

                response.Usage.OutputTokens,

                response.Usage.TotalTokens,

                stopwatch.ElapsedMilliseconds,

                HooshvareContextTurnStatuses.FromFinishReason(response.FinishReason),

                HooshvareContextTurnStatuses.ErrorFor(response.FinishReason));



            if (usage.SummarizationRecommended)

            {

                await AutoSummarizeAsync(contextSession, usage);

                usage = await BuildContextUsageAsync(contextSession);

            }



            if (persistSession && sessionId.HasValue)

            {

                await PersistAssistantMessageAsync(sessionId.Value, response.Content ?? string.Empty, input.MetadataJson, orchestration.WebResearch, input.ProgressTurnId);

                await SessionTitleService.TrySetFromFirstExchangeAsync(

                    sessionId.Value,

                    input.Message ?? string.Empty,

                    response.Content ?? string.Empty,

                    ownedSession: false);

            }



            await RecordAgentTurnAsync(

                definition,

                sessionId,

                new HooshvareRuntimeResultDto

                {

                    InputTokens = response.Usage.InputTokens,

                    OutputTokens = response.Usage.OutputTokens,

                    TotalTokens = response.Usage.TotalTokens,

                    Model = response.ModelId,

                    WorkspaceName = orchestration.WorkspaceBinding.WorkspaceName

                },

                cancellationToken);



            yield return MapResult(

                definition,

                orchestration.WorkspaceBinding,

                response.Content ?? string.Empty,

                response.ModelId,

                orchestration.RuntimeConfiguration.ModelConfigurationId,

                response.Usage.TotalTokens,

                response.Usage.InputTokens,

                response.Usage.OutputTokens,

                sessionId,

                orchestration.UsedRag,

                orchestration.UsedMcp,

                orchestration.RetrievedChunkCount,

                usage,

                effectiveConfiguration,

                orchestration.ResolvedRagProjectId,

                orchestration.RejectedRagProjectIds,

                orchestration.ResolvedRagWorkspaceName,

                orchestration.Citations,

                orchestration.RagSearch, orchestration.WebResearch);

            using (ChatAgentTurnRecording.SuppressInner())
            {
                await RememberLiveTurnAsync(definition, orchestration, sessionId, input.Message, response.Content, input.MetadataJson, cancellationToken);
            }

            yield break;

        }



        var contentBuilder = new System.Text.StringBuilder();

        string? model = null;

        int? totalTokens = null;

        int? inputTokens = null;

        int? outputTokens = null;



        var providerStream = ChatService.StreamAsync(orchestration.Request, cancellationToken)

                           .WithCancellation(cancellationToken);

        await using var providerStreamEnumerator = providerStream.GetAsyncEnumerator();

        while (true)

        {

            SufiAIChatStreamChunk chunk;

            try

            {

                if (!await providerStreamEnumerator.MoveNextAsync())

                {

                    break;

                }

                chunk = providerStreamEnumerator.Current;

            }

            catch (OperationCanceledException)

            {

                await AbandonLiveRunAsync(orchestration);

                throw;

            }

            catch (Exception exception)

            {

                stopwatch.Stop();

                Logger.LogError(exception, "Hooshvare runtime AI stream failed. HooshvareId={HooshvareId}", definition.Id);

                await AbandonLiveRunAsync(orchestration);

                throw HooshvareProviderErrorSanitizer.Sanitize(exception);

            }

            if (!string.IsNullOrEmpty(chunk.Content))

            {

                contentBuilder.Append(chunk.Content);

            }



            model = string.IsNullOrWhiteSpace(chunk.ModelId) ? model : chunk.ModelId;

            totalTokens = chunk.Usage?.TotalTokens ?? totalTokens;

            inputTokens = chunk.Usage?.InputTokens ?? inputTokens;

            outputTokens = chunk.Usage?.OutputTokens ?? outputTokens;



            yield return MapResult(

                definition,

                orchestration.WorkspaceBinding,

                contentBuilder.ToString(),

                model,

                orchestration.RuntimeConfiguration.ModelConfigurationId,

                totalTokens,

                inputTokens,

                outputTokens,

                sessionId,

                orchestration.UsedRag,

                orchestration.UsedMcp,

                orchestration.RetrievedChunkCount,

                await BuildContextUsageAsync(contextSession),

                effectiveConfiguration,

                orchestration.ResolvedRagProjectId,

                orchestration.RejectedRagProjectIds,

                orchestration.ResolvedRagWorkspaceName,

                orchestration.Citations,

                orchestration.RagSearch, orchestration.WebResearch);

        }

        stopwatch.Stop();



        if (persistSession && sessionId.HasValue)

        {

            var assistantContent = contentBuilder.ToString();

            await PersistAssistantMessageAsync(sessionId.Value, assistantContent, input.MetadataJson, orchestration.WebResearch, input.ProgressTurnId);

            await SessionTitleService.TrySetFromFirstExchangeAsync(

                sessionId.Value,

                input.Message,

                assistantContent,

                ownedSession: false);

        }



        var finalResponse = new SufiAIChatResponse

        {

            Content = contentBuilder.ToString(),

            ModelId = model ?? string.Empty,

            Usage = new SufiAITokenUsage

            {

                InputTokens = inputTokens,

                OutputTokens = outputTokens,

                TotalTokens = totalTokens

            }

        };

        await AuditLogger.LogAsync(definition, orchestration.WorkspaceBinding, contextSession.Id, orchestration.Request, finalResponse, orchestration.UsedRag, orchestration.UsedMcp, !string.IsNullOrWhiteSpace(input.MetadataJson), webResearch: orchestration.WebResearch);

        await RecordContextUsageAsync(contextSession, definition, orchestration, model, inputTokens, outputTokens, totalTokens, stopwatch.ElapsedMilliseconds, "Success", null);

        await RememberLiveTurnAsync(definition, orchestration, sessionId, input.Message, contentBuilder.ToString(), input.MetadataJson, cancellationToken);

    }

#endif



    protected virtual async Task<HooshvareDefinition> GetEnabledDefinitionAsync(Guid id)

    {

        var definition = await Repository.GetAsync(id);

        if (!await AvailabilityChecker.IsAvailableAsync(definition))

        {

            throw new BusinessException(AIHooshvareErrorCodes.HooshvareDisabled)

                .WithData("Id", id);

        }



        return definition;

    }



    protected virtual async Task<Guid?> PersistUserMessageIfRequiredAsync(

        HooshvareDefinition definition,

        HooshvareEffectiveConfigurationDto effectiveConfiguration,

        HooshvareRuntimeRequestDto input)

    {

        if (!(input.PersistChatSession ?? definition.PersistChatSession))

        {

            return null;

        }



        if (ChatIntegrationService == null)

        {

            throw new BusinessException("AIHooshvare:ChatUnavailable");

        }



        var sessionId = input.SessionId;

        if (!sessionId.HasValue)

        {

            var session = await ChatIntegrationService.CreateSessionAsync(new CreateChatSessionInput

            {

                Title = null,

                AccessMode = AccessMode.Internal,

                ConversationKind = ConversationKind.Assistant,

                ChannelOrigin = ChannelOrigin.Admin,

                AssistantWorkspaceId = effectiveConfiguration.WorkspaceId,

                AssistantWorkspaceName = effectiveConfiguration.WorkspaceName,

                AssistantId = definition.Id,

                ExternalOrchestration = true,

                Origin = ChatSessionOrigin.Contextual,

                ExtraProperties = ParseExtraProperties(input.MetadataJson),

                Participants = CurrentUser.Id.HasValue

                    ? new List<AddChatParticipantInput>

                    {

                        new()

                        {

                            UserId = CurrentUser.Id,

                            ParticipantKind = ChatMessageSenderKind.Operator,

                            DisplayName = CurrentUser.UserName

                        }

                    }

                    : new List<AddChatParticipantInput>()

            });

            sessionId = session.Id;

        }



        await ChatIntegrationService.PostOperatorMessageAsync(new PostOperatorMessageInput

        {

            SessionId = sessionId.Value,

            Body = input.Message,

            SenderUserId = CurrentUser.Id,

            ClientMessageId = input.UserMessageId,

            AccessMode = AccessMode.Internal,

            IsInternal = false,

            AttachmentFileIds = input.AttachmentFileIds,

            ExtraProperties = ParseExtraProperties(input.MetadataJson)

        });



        return sessionId;

    }



    protected virtual Task PersistAssistantMessageAsync(Guid sessionId, string message, string? metadataJson, HooshvareWebResearchDto? webResearch = null, Guid? turnId = null)

    {

        if (ChatIntegrationService == null)

        {

            throw new BusinessException("AIHooshvare:ChatUnavailable");

        }



        var properties = ParseExtraProperties(metadataJson);

        properties.Remove("webSources");

        if (webResearch?.Used == true)

            properties["webSources"] = webResearch.Sources.Select(source => new { source.Title, source.Url }).ToArray();

        return ChatIntegrationService.PostBotMessageAsync(new PostBotMessageInput

        {

            SessionId = sessionId,

            Body = message,

            AccessMode = AccessMode.Internal,

            IsInternal = false,

            ExtraProperties = properties,

            TurnId = turnId

        });

    }



    protected virtual ExtraPropertyDictionary ParseExtraProperties(string? metadataJson)

    {

        var extraProperties = new ExtraPropertyDictionary();

        if (string.IsNullOrWhiteSpace(metadataJson))

        {

            return extraProperties;

        }



        try

        {

            using var document = JsonDocument.Parse(metadataJson);

            if (document.RootElement.ValueKind != JsonValueKind.Object)

            {

                return extraProperties;

            }



            foreach (var property in document.RootElement.EnumerateObject())

            {

                if (property.Name.Equals("webSources", StringComparison.OrdinalIgnoreCase)) continue;

                extraProperties[property.Name] = property.Value.Clone();

            }

        }

        catch (JsonException ex)

        {

            Logger.LogWarning(ex, "Invalid hooshvare metadata JSON ignored during extra property parsing.");

        }



        return extraProperties;

    }



    protected virtual HooshvareRuntimeResultDto MapResult(

        HooshvareDefinition definition,

        HooshvareWorkspaceBinding workspaceBinding,

        string message,

        string? model,

        Guid? modelConfigurationId,

        int? totalTokens,

        int? inputTokens,

        int? outputTokens,

        Guid? sessionId,

        bool usedRag,

        bool usedMcp,

        int retrievedChunkCount,

        HooshvareContextUsageDto contextUsage,

        HooshvareEffectiveConfigurationDto effectiveConfiguration,

        Guid? resolvedRagProjectId,

        IReadOnlyCollection<Guid> rejectedRagProjectIds,

        string? resolvedRagWorkspaceName = null,

        IReadOnlyList<HooshvareRagCitationDto>? citations = null,

        HooshvareRagSearchDiagnosticsDto? ragSearch = null, HooshvareWebResearchDto? webResearch = null)

    {

        return new HooshvareRuntimeResultDto

        {

            HooshvareId = definition.Id,

            Message = message,

            WorkspaceId = workspaceBinding.WorkspaceId,

            WorkspaceName = workspaceBinding.WorkspaceName,

            PersistedChatSession = sessionId.HasValue,

            SessionId = sessionId,

            PromptVersion = definition.PromptVersion,

            EffectiveConfigurationFingerprint = effectiveConfiguration.Fingerprint,

            HasActiveOverride = effectiveConfiguration.HasActiveOverride,

            Model = model,

            ModelConfigurationId = modelConfigurationId,

            TotalTokens = totalTokens,

            InputTokens = inputTokens,

            OutputTokens = outputTokens,

            UsedRag = usedRag,

            UsedMcp = usedMcp,

            RetrievedChunkCount = retrievedChunkCount,

            RagSearch = ragSearch ?? new HooshvareRagSearchDiagnosticsDto(),

            WebResearch = webResearch ?? new(),

            ResolvedRagProjectId = resolvedRagProjectId,

            ResolvedRagWorkspaceName = resolvedRagWorkspaceName,

            RejectedRagProjectIds = rejectedRagProjectIds.ToList(),

            Citations = citations?.ToList() ?? new List<HooshvareRagCitationDto>(),

            ContextUsage = contextUsage

        };

    }



    protected virtual async Task<HooshvareContextSession> EnsureContextSessionAsync(

        HooshvareDefinition definition,

        HooshvareEffectiveConfigurationDto effectiveConfiguration,

        Guid? requestedSessionId,

        Guid? modelConfigurationId)

    {

        var workspace = await WorkspaceRepository.GetAsync(effectiveConfiguration.WorkspaceId);

        var chatRoute = await WorkspaceRuntimeConfigurationResolver.ResolveAsync(

            workspace.Id,

            AICapabilityType.ChatCompletion,

            HooshvareRuntimeOrchestrator.CreateChatRouteSelection(definition, modelConfigurationId));

        var model = NullIfWhiteSpace(chatRoute.ModelId) ?? workspace.Model;

        var maxContextTokens = chatRoute.MaxContextTokens > 0

            ? chatRoute.MaxContextTokens

            : 200000;



        if (requestedSessionId.HasValue)

        {

            var existing = await ContextSessionRepository.FindAsync(requestedSessionId.Value);

            if (existing != null)

            {

                existing.UpdateWorkspace(workspace.Id, workspace.Name, model, maxContextTokens);

                await ContextSessionRepository.UpdateAsync(existing, autoSave: true);

                return existing;

            }

        }



        var session = new HooshvareContextSession(

            requestedSessionId ?? GuidGenerator.Create(),

            CurrentTenant.Id,

            definition.Id,

            workspace.Id,

            workspace.Name,

            model,

            maxContextTokens);



        await ContextSessionRepository.InsertAsync(session, autoSave: true);

        return session;

    }



    private static string? NullIfWhiteSpace(string? value)

    {

        return string.IsNullOrWhiteSpace(value) ? null : value;

    }



    protected virtual async Task<HooshvareContextUsageDto> RecordContextUsageAsync(

        HooshvareContextSession session,

        HooshvareDefinition definition,

        HooshvareOrchestrationResult orchestration,

        string? model,

        int? inputTokens,

        int? outputTokens,

        int? totalTokens,

        long durationMs,

        string status,

        string? errorMessage)

    {

        var estimatedTokens = orchestration.Segments.Sum(segment => segment.EstimatedTokens);

        var turn = new HooshvareContextTurn(

            GuidGenerator.Create(),

            CurrentTenant.Id,

            session.Id,

            definition.Id,

            orchestration.WorkspaceBinding.WorkspaceId,

            orchestration.WorkspaceBinding.WorkspaceName,

            model,

            estimatedTokens,

            orchestration.UsedRag,

            orchestration.UsedMcp,

            durationMs,

            status,

            errorMessage);

        turn.WebResearchAttempted = orchestration.WebResearch.Attempted;

        turn.UsedWebResearch = orchestration.WebResearch.Used;

        turn.WebSourceCount = orchestration.WebResearch.Sources.Count;

        turn.WebResearchDurationMs = orchestration.WebResearch.DurationMilliseconds;

        turn.WebFetchSuccessCount = orchestration.WebResearch.FetchSuccessCount;

        turn.WebFetchFailureCount = orchestration.WebResearch.FetchFailureCount;

        turn.WebResearchFailureCode = orchestration.WebResearch.FailureCode;

        turn.SetUsage(inputTokens, outputTokens, totalTokens);

        await ContextTurnRepository.InsertAsync(turn, autoSave: true);



        foreach (var segment in orchestration.Segments)

        {

            await ContextSegmentRepository.InsertAsync(

                new HooshvareContextSegment(

                    GuidGenerator.Create(),

                    CurrentTenant.Id,

                    session.Id,

                    turn.Id,

                    segment.Key,

                    segment.DisplayName,

                    segment.EstimatedTokens,

                    segment.SortOrder),

                autoSave: true);

        }



        return await BuildContextUsageAsync(session);

    }



    protected virtual async Task<HooshvareContextUsageDto> BuildContextUsageAsync(HooshvareContextSession session)

    {

        return await HooshvareContextUsageBuilder.BuildAsync(

            session, ContextTurnRepository, ContextSegmentRepository, ContextOptions);

    }



    protected virtual async Task AutoSummarizeAsync(HooshvareContextSession session, HooshvareContextUsageDto usage)

    {

        if (!string.IsNullOrWhiteSpace(session.CurrentSummary)

            && !session.CurrentSummary.StartsWith("Automatic summary v", StringComparison.Ordinal)

            && !session.CurrentSummary.StartsWith(WorkingMemorySummarizer.Marker, StringComparison.Ordinal))

        {

            return;

        }



        var transcript = $"Context reached {usage.UsedPercent:N0}% ({usage.UsedTokens}/{usage.MaxContextTokens}). {session.CurrentSummary}";

        string summary;

        try

        {

            summary = await LazyServiceProvider.LazyGetRequiredService<IWorkingMemorySummarizer>()

                .SummarizeAsync(session.WorkspaceName, session.CurrentSummary, transcript);

        }

        catch (Exception exception)

        {

            var accounting = $"Automatic summary v{session.SummaryVersion + 1}: context reached {usage.UsedPercent}% ({usage.UsedTokens}/{usage.MaxContextTokens} estimated tokens). Older conversation is represented by this compact summary.";

            summary = await ContextBudget.SummarizeOrAccountingAsync(
                () => throw exception,
                accounting,
                error => Logger.LogWarning(error, "Hooshvare automatic summary used the accounting fallback. SessionId={SessionId}", session.Id));

        }



        session.SetSummary(summary);

        await ContextSessionRepository.UpdateAsync(session, autoSave: true);

    }



    protected virtual async Task<string?> ResolveSessionSummaryAsync(

        Guid hooshvareId,

        Guid? sessionId,

        string? requestedSummary,

        HooshvareContextSession contextSession,

        CancellationToken cancellationToken)

    {

        if (!string.IsNullOrWhiteSpace(requestedSummary))

        {

            return requestedSummary;

        }



        if (sessionId.HasValue)

        {

            var cached = await SessionMemoryStore.GetAsync(hooshvareId, sessionId.Value, cancellationToken);

            if (!string.IsNullOrWhiteSpace(cached))

            {

                return cached;

            }

        }



        return contextSession.CurrentSummary;

    }



    protected virtual async Task PersistWorkingMemoryAsync(

        Guid hooshvareId,

        Guid? sessionId,

        HooshvareContextSession contextSession,

        HooshvareOrchestrationResult orchestration,

        CancellationToken cancellationToken)

    {

        var memory = HooshvareRagRuntimeOptionsDefaults.CapSessionMemory(orchestration.SessionMemory);

        if (string.IsNullOrWhiteSpace(memory))

        {

            return;

        }



        if (sessionId.HasValue)

        {

            await SessionMemoryStore.SetAsync(hooshvareId, sessionId.Value, memory, cancellationToken);

        }



        if (!orchestration.SessionMemoryChanged

            || string.Equals(contextSession.CurrentSummary, memory, StringComparison.Ordinal))

        {

            return;

        }



        contextSession.SetSummary(memory);

        await ContextSessionRepository.UpdateAsync(contextSession, autoSave: true);

    }

}

