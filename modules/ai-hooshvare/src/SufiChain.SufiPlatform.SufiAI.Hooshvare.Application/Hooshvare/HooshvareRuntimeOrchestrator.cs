using System.Text;

using System.Text.Json;

using System.Linq;

using Microsoft.Extensions.Logging;

using Microsoft.Extensions.Localization;

using SufiChain.SufiPlatform.SufiAI;

using SufiChain.SufiPlatform.SufiAI.Workspaces;

using SufiChain.SufiPlatform.SufiAI.MCP.Abstractions;

using SufiChain.SufiPlatform.Data;

using Volo.Abp.DependencyInjection;



namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;



public class HooshvareRuntimeOrchestrator : ITransientDependency

{

    private readonly HooshvareWebResearchService? _webResearch;

    private readonly HooshvareDecisionPreflight? _preflight;

    private readonly HooshvareRagRetrievalService _ragRetrieval;

    private readonly IHooshvareRagProjectBindingRepository _ragProjectBindingRepository;

    private readonly IMCPToolRegistry _mcpToolRegistry;

    private readonly HooshvareBusinessLocalizationService _businessLocalization;

    private readonly IStringLocalizerFactory _stringLocalizerFactory;

    private readonly ILogger<HooshvareRuntimeOrchestrator> _logger;

    private readonly HooshvareContextTokenEstimator _tokenEstimator;



    private readonly IHooshvareWorkspaceResolver _workspaceResolver;

    private readonly IWorkspaceRuntimeConfigurationResolver _runtimeConfigurationResolver;

    private readonly IWorkspaceGuardrailService _workspaceGuardrailService;

    private readonly IHooshvareRagIndexingWorkspaceResolver _ragIndexingWorkspaceResolver;

    private readonly IHooshvareContextFieldRegistry _contextFieldRegistry;



    public HooshvareRuntimeOrchestrator(

        HooshvareRagRetrievalService ragRetrieval,

        IHooshvareRagProjectBindingRepository ragProjectBindingRepository,

        IMCPToolRegistry mcpToolRegistry,

        HooshvareBusinessLocalizationService businessLocalization,

        IStringLocalizerFactory stringLocalizerFactory,

        IHooshvareWorkspaceResolver workspaceResolver,

        IWorkspaceRuntimeConfigurationResolver runtimeConfigurationResolver,

        HooshvareContextTokenEstimator tokenEstimator,

        IWorkspaceGuardrailService workspaceGuardrailService,

        IHooshvareRagIndexingWorkspaceResolver ragIndexingWorkspaceResolver,

        IHooshvareContextFieldRegistry contextFieldRegistry,

        ILogger<HooshvareRuntimeOrchestrator> logger, HooshvareWebResearchService? webResearch = null,
        HooshvareDecisionPreflight? preflight = null)

    {

        _ragIndexingWorkspaceResolver = ragIndexingWorkspaceResolver;

        _contextFieldRegistry = contextFieldRegistry;

        _ragRetrieval = ragRetrieval;

        _ragProjectBindingRepository = ragProjectBindingRepository;

        _mcpToolRegistry = mcpToolRegistry;

        _businessLocalization = businessLocalization;

        _stringLocalizerFactory = stringLocalizerFactory;

        _workspaceResolver = workspaceResolver;

        _runtimeConfigurationResolver = runtimeConfigurationResolver;

        _tokenEstimator = tokenEstimator;

        _workspaceGuardrailService = workspaceGuardrailService;

        _logger = logger;

        _webResearch = webResearch;

        _preflight = preflight;

    }



    public virtual async Task<HooshvareOrchestrationResult> PrepareRequestAsync(

        HooshvareDefinition definition,

        HooshvareRuntimeRequestDto input,

        HooshvareEditableConfigurationDto? effectiveConfiguration = null,

        CancellationToken cancellationToken = default)

    {

        ValidateRequiredContext(definition, input.MetadataJson);



        var configuration = effectiveConfiguration;

        var options = CloneRuntimeOptions(definition.RuntimeOptions);

        if (configuration != null)

        {

            options.Temperature = configuration.Temperature;

            options.UseWebSearch = configuration.UseWebSearch;

            options.WebSearchMaxResults = configuration.WebSearchMaxResults;

            options.WebSearchMaxPagesToFetch = configuration.WebSearchMaxPagesToFetch;

            options.UseMcpTools = configuration.UseMcpTools;

            options.AllowedMcpToolNames = configuration.AllowedMcpToolNames.ToList();

            HooshvareRagRuntimeOptionsDefaults.ApplyEditableRag(options, configuration);

        }

        if (input.SuppressMcpTools)
        {
            options.UseMcpTools = false;
            options.AllowedMcpToolNames = new List<string>();
        }
        else if (input.McpToolNames is { Count: > 0 })
        {
            options.UseMcpTools = true;
            options.AllowedMcpToolNames = input.McpToolNames.ToList();
        }



        var workspaceId = configuration?.WorkspaceId ?? definition.WorkspaceId;

        var workspaceBinding = await _workspaceResolver.ResolveAsync(workspaceId, cancellationToken);

        options.UseWebSearch = HooshvareWebSearchGate.Apply(options.UseWebSearch, workspaceBinding);

        await _workspaceGuardrailService.EnsureCanExecuteAsync(workspaceBinding.WorkspaceId, cancellationToken);

        var requiresToolCalling = options.UseMcpTools && (options.AllowedMcpToolNames?.Count ?? 0) > 0;

        var preflight = _preflight == null
            ? new HooshvareDecisionPreflightResult()
            : await _preflight.TryAsync(
                workspaceBinding.WorkspaceId,
                definition,
                input,
                options,
                definition.AllowedModelConfigurationIds,
                cancellationToken);

        var selection = CreateChatRouteSelection(
            definition,
            input.ModelConfigurationId ?? preflight.ChatRouteId,
            requiresToolCalling);

        var runtimeConfiguration = await _runtimeConfigurationResolver.ResolveAsync(

            workspaceBinding.WorkspaceId,

            AICapabilityType.ChatCompletion,

            selection,

            cancellationToken);

        try

        {

            _runtimeConfigurationResolver.EnsureReady(runtimeConfiguration, requiresToolCalling);

        }

        catch (Volo.Abp.BusinessException exception) when (

            definition.Kind == HooshvareKind.Agent &&

            requiresToolCalling &&

            (exception.Code == AIErrorCodes.McpWorkspaceNotReady ||

             exception.Code == AIErrorCodes.McpProviderNotSupported))

        {

            throw new SufiChain.SufiPlatform.BusinessException(SufiChain.SufiPlatform.SufiCom.Chat.ChatErrorCodes.AgentNeedsToolCallingModel);

        }

        var configuredRagProjectIds = configuration?.RagProjectIds ?? [];

        options = HooshvareRagRuntimeOptionsDefaults.ApplyProjectRagDefaults(options, configuredRagProjectIds);

        if (options.UseRag && string.IsNullOrWhiteSpace(options.RagSourceName))

        {

            await HealEmptyKnowledgeBaseSourceAsync(definition.Id, options, cancellationToken);

        }

        Guid? resolvedRagProjectId = null;

        string? resolvedRagWorkspaceName = null;

        var rejectedRagProjectIds = new List<Guid>();

        _logger.LogDebug(

            "Preparing hooshvare runtime request. HooshvareId={HooshvareId}, HooshvareKey={HooshvareKey}, Purpose={Purpose}, WorkspaceId={WorkspaceId}, WorkspaceName={WorkspaceName}, IsReady={IsReady}, UseRag={UseRag}, UseMcpTools={UseMcpTools}, InputHistoryCount={HistoryCount}, MessageLength={MessageLength}",

            definition.Id,

            definition.Key,

            definition.Purpose,

            workspaceBinding.WorkspaceId,

            workspaceBinding.WorkspaceName,

            workspaceBinding.IsReady,

            options.UseRag,

            options.UseMcpTools,

            input.ConversationHistory.Count,

            input.Message?.Length ?? 0);



        // Effective/override config may still store a business localization key (e.g.

        // "Hooshvare:SufiCalendar:Assistant:SystemPrompt"). Resolve at request time — same as playground.

        var systemPromptSource = configuration?.SystemPrompt ?? definition.SystemPrompt;

        var request = new SufiAIChatRequest

        {

            WorkspaceName = workspaceBinding.WorkspaceName,

            ModelConfigurationId = input.ModelConfigurationId,
            ReasoningEffort = input.ReasoningEffort,

            SystemPrompt = _businessLocalization.ResolveText(

                definition.LocalizationResourceName,

                systemPromptSource),

            Temperature = input.Temperature ?? options.Temperature,

            ResponseSchema = input.ResponseSchema,

            Messages = input.ConversationHistory.Select(message => new SufiAIChatMessage

            {

                Role = message.Role,

                Content = message.Content,

                ContentParts = message.ContentParts.Select(part => new SufiAIChatContentPart

                {

                    Type = part.Type,

                    Text = part.Text,

                    MimeType = part.MimeType,

                    DataUrl = part.DataUrl,

                    FileName = part.FileName

                }).ToList()

            }).ToList()

        };

        var segments = new List<HooshvareContextSegmentUsageDto>

        {

            CreateSegment(HooshvareContextSegmentKeys.SystemPrompt, "System Prompt", request.SystemPrompt, 10),

            CreateSegment(HooshvareContextSegmentKeys.Conversation, "Conversation", request.Messages, 30)

        };



        var promptBuilder = new StringBuilder();

        var retrievedChunks = new List<SufiAIDocumentChunk>();

        var ragSearch = new HooshvareRagSearchDiagnosticsDto();

        var sessionMemory = input.SessionSummary;

        var sessionMemoryChanged = false;

        if (options.UseRag)

        {

            var ragProject = await ResolveRagProjectIdAsync(
                definition,
                input,
                options,
                configuredRagProjectIds,
                cancellationToken);
            resolvedRagProjectId = ragProject.ProjectId;
            rejectedRagProjectIds = ragProject.RejectedProjectIds;
            if (ragProject.ShouldSkipSearch)
            {
                // sufi-chain#341 (G-174/G-313): a ticket without a project, or a project id that is not
                // bound to this Hooshvare, used to fail the whole turn with an empty BusinessException.
                // Answer without knowledge-base search instead and record why.
                _logger.LogWarning(
                    "Hooshvare RAG search skipped: no usable project. HooshvareId={HooshvareId}, Reason={Reason}, BoundProjectCandidates={RejectedProjectIds}",
                    definition.Id,
                    ragProject.SkipReasonCode,
                    rejectedRagProjectIds);
                ragSearch = new HooshvareRagSearchDiagnosticsDto
                {
                    Outcome = HooshvareRagSearchOutcome.Unavailable,
                    ReasonCode = ragProject.SkipReasonCode
                };
                promptBuilder.AppendLine("Knowledge base search is unavailable for this request because no knowledge-base project applies. Answer from the conversation only and do not invent knowledge-base facts.");
            }



            else
            {
                try

                {

                    resolvedRagWorkspaceName = await ResolveRagSearchWorkspaceNameAsync(

                        definition,

                        workspaceBinding,

                        options,

                        resolvedRagProjectId,

                        cancellationToken);

                }

                catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)

                {

                    throw;

                }

                catch (Exception exception) when (!cancellationToken.IsCancellationRequested)

                {

                    resolvedRagWorkspaceName = workspaceBinding.WorkspaceName;

                    _logger.LogWarning(

                        exception,

                        "Failed to resolve the RAG indexing workspace; falling back to the chat workspace. HooshvareId={HooshvareId}, WorkspaceName={WorkspaceName}",

                        definition.Id,

                        workspaceBinding.WorkspaceName);

                }



                var retrieval = await _ragRetrieval.RetrieveAsync(

                    new HooshvareRagRetrievalRequest

                    {

                        HooshvareId = definition.Id,

                        Input = input,

                        Options = options,

                        ChatWorkspaceName = workspaceBinding.WorkspaceName,

                        RagWorkspaceName = resolvedRagWorkspaceName ?? workspaceBinding.WorkspaceName,

                        ResolvedProjectId = resolvedRagProjectId,

                        HooshvareKey = definition.Key,

                        SearchKbDecision = preflight.SearchKb

                    },

                    cancellationToken);



                retrievedChunks = retrieval.Chunks;

                ragSearch = retrieval.Diagnostics;

                sessionMemory = retrieval.Memory ?? sessionMemory;

                sessionMemoryChanged = retrieval.MemoryChanged;

                if (!string.IsNullOrWhiteSpace(retrieval.UnavailableNotice))

                {

                    promptBuilder.AppendLine(retrieval.UnavailableNotice);

                }



                _logger.LogInformation(

                    "Hooshvare RAG search completed. HooshvareId={HooshvareId}, WorkspaceName={WorkspaceName}, RagWorkspaceName={RagWorkspaceName}, ProjectId={ProjectId}, MinSimilarity={MinSimilarity}, RetrievedChunkCount={RetrievedChunkCount}, RagQueryMode={RagQueryMode}, RagSearchOutcome={RagSearchOutcome}, RagSearchAttemptCount={RagSearchAttemptCount}",

                    definition.Id,

                    workspaceBinding.WorkspaceName,

                    resolvedRagWorkspaceName,

                    resolvedRagProjectId,

                    HooshvareRagRuntimeOptionsDefaults.ResolveSearchMinSimilarity(options.RagMinSimilarity),

                    retrievedChunks.Count,

                    ragSearch.QueryMode,

                    ragSearch.Outcome,

                    ragSearch.AttemptCount);
            }

            if (retrievedChunks.Count > 0)

            {

                promptBuilder.AppendLine("Retrieved context:");

                foreach (var chunk in retrievedChunks)

                {

                    promptBuilder.Append("- ").AppendLine(chunk.Content);

                }

                segments.Add(CreateSegment(

                    HooshvareContextSegmentKeys.RagKnowledge,

                    "KB/RAG",

                    retrievedChunks.Select(chunk => new SufiAIChatMessage { Role = SufiAIChatRoles.System, Content = chunk.Content }),

                    40));

            }

        }



        if (!string.IsNullOrWhiteSpace(sessionMemory))

        {

            request.Messages.Add(new SufiAIChatMessage

            {

                Role = SufiAIChatRoles.System,

                Content = "Conversation summary so far:\n" + sessionMemory

            });

            segments.Add(CreateSegment(HooshvareContextSegmentKeys.Summary, "Summary", sessionMemory, 20));

        }



        var webResearch = _webResearch == null

            ? (options.UseWebSearch ? throw new InvalidOperationException("Web research service is not registered.") : new HooshvareWebResearchResult())

            : await _webResearch.ResearchAsync(input.Message ?? string.Empty, options, cancellationToken, preflight.WebRequired);

        if (webResearch.Diagnostics.Attempted)

        {

            var trace = webResearch.Diagnostics;

            _logger.LogInformation("Hooshvare web research. HooshvareId={HooshvareId}, TenantId={TenantId}, WorkspaceId={WorkspaceId}, Trigger={Trigger}, Sources={Sources}, DurationMs={DurationMs}, FailureCode={FailureCode}, QueryHash={QueryHash}",

                definition.Id, definition.TenantId, workspaceBinding.WorkspaceId, trace.TriggerReason, trace.Sources.Count,

                trace.DurationMilliseconds, trace.FailureCode,

                Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(Encoding.UTF8.GetBytes(input.Message ?? string.Empty))));

        }

        if (!string.IsNullOrWhiteSpace(webResearch.Context))

        {

            promptBuilder.AppendLine(webResearch.Context);

            segments.Add(CreateSegment("WebKnowledge", "Web research", webResearch.Context, 45));

        }



        List<IMCPTool> allowedTools = new();

        var resolutionDiagnostics = new List<MCPToolResolutionDiagnostic>();

        if (options.UseMcpTools && options.AllowedMcpToolNames.Count > 0)

        {

            var resolution = await _mcpToolRegistry.ResolveAsync(options.AllowedMcpToolNames, cancellationToken);

            allowedTools = resolution.Tools;

            resolutionDiagnostics = resolution.Diagnostics;



            _logger.LogDebug(

                "Hooshvare MCP tools resolved. HooshvareId={HooshvareId}, WorkspaceName={WorkspaceName}, RequestedToolCount={RequestedToolCount}, AllowedToolCount={AllowedToolCount}, DiagnosticCount={DiagnosticCount}",

                definition.Id,

                workspaceBinding.WorkspaceName,

                options.AllowedMcpToolNames.Count,

                allowedTools.Count,

                resolutionDiagnostics.Count);



            foreach (var diagnostic in resolutionDiagnostics)

            {

                _logger.LogWarning(

                    "Hooshvare MCP tool omitted. HooshvareId={HooshvareId}, ToolName={ToolName}, Code={Code}, Message={Message}",

                    definition.Id,

                    diagnostic.ToolName,

                    diagnostic.Code,

                    diagnostic.Message);

            }



            if (allowedTools.Count > 0)

            {

                var toolsBuilder = new StringBuilder();

                toolsBuilder.AppendLine();

                toolsBuilder.AppendLine("Internal tools for this turn. Call them by the names in parentheses. Never write those names, the word MCP, or parameter names in the reply:");

                foreach (var tool in allowedTools)

                {

                    var displayName = McpToolLocalizationHelper.ResolveToolDisplayName(

                        _stringLocalizerFactory,

                        tool.Name,

                        BusinessLocalizationKeys.McpToolDisplayName(tool.Name));

                    var description = McpToolLocalizationHelper.ResolveToolDescription(

                        _stringLocalizerFactory,

                        tool.Name,

                        tool.Description);



                    toolsBuilder.Append("- ")

                        .Append(displayName)

                        .Append(" (")

                        .Append(tool.Name)

                        .Append("): ")

                        .AppendLine(description);

                }

                promptBuilder.Append(toolsBuilder);

                segments.Add(CreateSegment(HooshvareContextSegmentKeys.McpTools, "MCP & dynamic tools", toolsBuilder.ToString(), 50));

            }

        }



        var contextBuilder = new StringBuilder();

        AppendRequestContext(contextBuilder, input.MetadataJson);

        if (contextBuilder.Length > 0)

        {

            promptBuilder.Append(contextBuilder);

            segments.Add(CreateSegment(HooshvareContextSegmentKeys.Metadata, "Metadata", contextBuilder.ToString(), 70));

        }



        var lockedLanguage = HooshvareReplyLanguage.Detect(input.ConversationHistory, input.Message);

        var replyPolicy = HooshvareReplyPolicy.Build(hideInternalNames: allowedTools.Count > 0, lockedLanguage);

        promptBuilder.AppendLine();

        promptBuilder.AppendLine(replyPolicy);

        segments.Add(CreateSegment(HooshvareReplyPolicy.ContextSegmentKey, "Reply language", replyPolicy, 80));



        if (promptBuilder.Length > 0)

        {

            // OpenAI-compatible Chat Completions puts SystemPrompt in the first `role=system`

            // message. A later Messages system block (RAG + hooshvareContext) is dropped by some

            // gateways — `cx/gpt-5.6-luna` billed ~322 input tokens while the audit still showed

            // eight KB chunks — so the model answered from general knowledge. Append per-turn

            // retrieval here; do not rewrite the stored hooshvare definition prompt.

            var injection = promptBuilder.ToString().Trim();

            request.SystemPrompt = string.IsNullOrWhiteSpace(request.SystemPrompt)

                ? injection

                : request.SystemPrompt.TrimEnd() + Environment.NewLine + Environment.NewLine + injection;

        }

        if (!string.IsNullOrWhiteSpace(input.InstructionPreamble))
        {
            request.SystemPrompt = string.IsNullOrWhiteSpace(request.SystemPrompt)
                ? input.InstructionPreamble.Trim()
                : request.SystemPrompt.TrimEnd() + Environment.NewLine + Environment.NewLine + input.InstructionPreamble.Trim();
        }



        request.Messages.Add(new SufiAIChatMessage

        {

            Role = SufiAIChatRoles.User,

            Content = input.Message ?? string.Empty,

            ContentParts = input.MessageContentParts.Select(part => new SufiAIChatContentPart

            {

                Type = part.Type,

                Text = part.Text,

                MimeType = part.MimeType,

                DataUrl = part.DataUrl

            }).ToList()

        });

        segments.Add(CreateSegment(HooshvareContextSegmentKeys.Conversation, "Conversation", input.Message, 30));



        _logger.LogDebug(

            "Hooshvare runtime request prepared. HooshvareId={HooshvareId}, WorkspaceName={WorkspaceName}, RequestMessageCount={RequestMessageCount}, UsedRag={UsedRag}, UsedMcp={UsedMcp}",

            definition.Id,

            workspaceBinding.WorkspaceName,

            request.Messages.Count,

            retrievedChunks.Count > 0,

            allowedTools.Count > 0);



        return new HooshvareOrchestrationResult

        {

            Request = request,

            WorkspaceBinding = workspaceBinding,

            RuntimeConfiguration = runtimeConfiguration,

            AllowedModelConfigurationIds = definition.AllowedModelConfigurationIds.ToList(),

            UsedRag = retrievedChunks.Count > 0,

            RagSearch = ragSearch,

            UsedMcp = options.UseMcpTools && allowedTools.Count > 0,

            // Keep the original non-streaming auto-tool path. Form Creator's streaming

            // continuation produced unmatched tool results on the Luna routes.

            BufferMcpStreamingResponse = false,

            WebResearch = webResearch.Diagnostics,

            RetrievedChunkCount = retrievedChunks.Count,

            Citations = MapCitations(retrievedChunks, options.RagTopK),

            ResolvedRagProjectId = resolvedRagProjectId,

            ResolvedRagWorkspaceName = resolvedRagWorkspaceName,

            RejectedRagProjectIds = rejectedRagProjectIds,

            AllowedMcpToolNames = allowedTools.Select(tool => tool.Name).ToList(),

            McpResolutionDiagnostics = resolutionDiagnostics,

            SessionMemory = sessionMemory,

            SessionMemoryChanged = sessionMemoryChanged,

            Segments = segments.Where(segment => segment.EstimatedTokens > 0).ToList(),

            // sufi-chain#384 slice 5: resolve the agent's stored tool scope once at turn entry.
            AgentToolScope = ResolveAgentToolScope(definition.GetAgentToolScope())

        };

    }



    /// <summary>
    /// sufi-chain#384 slice 5: maps a Hooshvare's stored scope string to the tool-call enum.
    /// <c>null</c> means the agent inherits the user's own permissions.
    /// </summary>
    private static AgentToolScope? ResolveAgentToolScope(string? storedScope)
        => HooshvareAgentToolScopeValues.Resolve(storedScope) switch
        {
            HooshvareAgentToolScopeValues.ReadOnly => AgentToolScope.ReadOnly,
            HooshvareAgentToolScopeValues.Full => AgentToolScope.Full,
            _ => null
        };



    private HooshvareContextSegmentUsageDto CreateSegment(string key, string displayName, string? text, int sortOrder)

    {

        return new HooshvareContextSegmentUsageDto

        {

            Key = key,

            DisplayName = displayName,

            EstimatedTokens = _tokenEstimator.EstimateText(text),

            SortOrder = sortOrder

        };

    }



    private HooshvareContextSegmentUsageDto CreateSegment(

        string key,

        string displayName,

        IEnumerable<SufiAIChatMessage> messages,

        int sortOrder)

    {

        return new HooshvareContextSegmentUsageDto

        {

            Key = key,

            DisplayName = displayName,

            EstimatedTokens = _tokenEstimator.EstimateMessages(messages),

            SortOrder = sortOrder

        };

    }



    private static HooshvareRuntimeOptions CloneRuntimeOptions(HooshvareRuntimeOptions source)

    {

        source ??= new HooshvareRuntimeOptions();

        return new HooshvareRuntimeOptions

        {

            Temperature = source.Temperature,

            UseRag = source.UseRag,

            UseWebSearch = source.UseWebSearch,

            WebSearchMaxResults = source.WebSearchMaxResults,

            WebSearchMaxPagesToFetch = source.WebSearchMaxPagesToFetch,

            RagTopK = source.RagTopK,

            RagMinSimilarity = source.RagMinSimilarity,

            RagArticleExpandMinSimilarity = source.RagArticleExpandMinSimilarity,

            RagArticleExpandMaxResults = source.RagArticleExpandMaxResults,

            RagSourceName = source.RagSourceName,

            RagMetadataFilters = new Dictionary<string, string>(

                source.RagMetadataFilters ?? new Dictionary<string, string>(),

                StringComparer.OrdinalIgnoreCase),

            RagFilterByProjectId = source.RagFilterByProjectId,

            UseMcpTools = source.UseMcpTools,

            AllowedMcpToolNames = (source.AllowedMcpToolNames ?? []).ToList(),

            AllowComposerEmoji = source.AllowComposerEmoji,

            AllowComposerAudio = source.AllowComposerAudio,

            AllowComposerAttachment = source.AllowComposerAttachment,

            AllowComposerContext = source.AllowComposerContext

        };

    }



    /// <summary>

    /// HooshvaresPage / playground saves can leave <see cref="HooshvareRuntimeOptions.RagSourceName"/> empty

    /// while <c>HooshvareRagProjectBinding</c> rows still exist. Without KnowledgeBase the orchestrator

    /// skips project resolution and searches the chat workspace, which is not where HelpDesk indexes.

    /// </summary>

    private async Task HealEmptyKnowledgeBaseSourceAsync(

        Guid hooshvareId,

        HooshvareRuntimeOptions options,

        CancellationToken cancellationToken)

    {

        var bindings = await _ragProjectBindingRepository.GetListByHooshvareAsync(

            hooshvareId,

            HooshvareRagRuntimeOptionsDefaults.KnowledgeBaseSourceName,

            cancellationToken: cancellationToken);

        if (!bindings.Any(binding => binding.IsEnabled))

        {

            return;

        }



        options.RagSourceName = HooshvareRagRuntimeOptionsDefaults.KnowledgeBaseSourceName;

        options.RagFilterByProjectId = true;

        _logger.LogWarning(

            "Healed empty RagSourceName from KnowledgeBase bindings. HooshvareId={HooshvareId}",

            hooshvareId);

    }



    /// <summary>

    /// Authorization was already decided by <see cref="ResolveRagProjectIdAsync"/> (binding + projectId filter).

    /// Here we only pick the workspace that physically holds the project's embeddings, so a hooshvare whose

    /// chat workspace differs from the project's RagIndexing workspace still finds its vectors.

    /// </summary>

    private async Task<string> ResolveRagSearchWorkspaceNameAsync(

        HooshvareDefinition definition,

        HooshvareWorkspaceBinding workspaceBinding,

        HooshvareRuntimeOptions options,

        Guid? resolvedProjectId,

        CancellationToken cancellationToken)

    {

        if (HooshvareRagSourceNames.IsHooshvareKnowledgeBase(options.RagSourceName))

        {

            // The knowledge library is always indexed into the definition's workspace, even when a
            // configuration override chats through another workspace.
            if (definition.WorkspaceId == workspaceBinding.WorkspaceId)

            {

                return workspaceBinding.WorkspaceName;

            }

            return (await _workspaceResolver.ResolveAsync(definition.WorkspaceId, cancellationToken)).WorkspaceName;

        }

        if (!resolvedProjectId.HasValue || string.IsNullOrWhiteSpace(options.RagSourceName))

        {

            return workspaceBinding.WorkspaceName;

        }



        var indexingWorkspace = await _ragIndexingWorkspaceResolver.ResolveAsync(

            resolvedProjectId.Value,

            options.RagSourceName.Trim(),

            cancellationToken);



        if (indexingWorkspace == null || string.IsNullOrWhiteSpace(indexingWorkspace.WorkspaceName))

        {

            _logger.LogWarning(

                "No RAG indexing workspace resolved for project; falling back to the hooshvare workspace. HooshvareId={HooshvareId}, ProjectId={ProjectId}, SourceName={SourceName}, WorkspaceName={WorkspaceName}",

                definition.Id,

                resolvedProjectId,

                options.RagSourceName,

                workspaceBinding.WorkspaceName);

            return workspaceBinding.WorkspaceName;

        }



        return indexingWorkspace.WorkspaceName;

    }



    private async Task<HooshvareRagProjectResolver.Result> ResolveRagProjectIdAsync(
        HooshvareDefinition definition,
        HooshvareRuntimeRequestDto input,
        HooshvareRuntimeOptions options,
        IReadOnlyCollection<Guid> configuredProjectIds,
        CancellationToken cancellationToken)
    {
        if (!HooshvareRagSourceNames.IsHelpDeskKnowledgeBase(options.RagSourceName))
        {
            return new HooshvareRagProjectResolver.Result(null, [], null);
        }

        var bindings = await _ragProjectBindingRepository.GetListByHooshvareAsync(
            definition.Id,
            HooshvareRagSourceNames.HelpDeskKnowledgeBase,
            cancellationToken: cancellationToken);
        var context = HooshvareRequestContextMetadata.TryParseContext(input.MetadataJson);
        Guid? requestedProjectId = context.TryGetValue("projectId", out var rawProjectId)
                                   && Guid.TryParse(rawProjectId, out var explicitProjectId)
            ? explicitProjectId
            : null;

        return HooshvareRagProjectResolver.Resolve(
            bindings.Where(binding => binding.IsEnabled).Select(binding => binding.ProjectId),
            configuredProjectIds,
            requestedProjectId);
    }

    private static void AppendRequestContext(StringBuilder promptBuilder, string? metadataJson)

    {

        var context = HooshvareRequestContextMetadata.TryParseContext(metadataJson);

        if (context.Count == 0)

        {

            return;

        }



        promptBuilder.AppendLine();

        promptBuilder.AppendLine("hooshvareContext (authoritative for this user message only — do not reuse from conversation history):");

        foreach (var (key, value) in context)

        {

            promptBuilder.Append("- ")

                .Append(key)

                .Append(": ")

                .AppendLine(value);

        }

    }



    private void ValidateRequiredContext(

        HooshvareDefinition definition,

        string? metadataJson)

    {

        var requiredKeys = definition.GetRequiredContextKeys();

        var context = HooshvareRequestContextMetadata.TryParseContext(metadataJson);

        if (requiredKeys.Count > 0)

        {

            var missingKeys = requiredKeys

                .Where(key => !context.TryGetValue(key, out var value) || string.IsNullOrWhiteSpace(value))

                .ToList();

            if (missingKeys.Count > 0)

            {

                throw new Volo.Abp.BusinessException(AIHooshvareErrorCodes.MissingRequiredContext)

                    .WithData("HooshvareKey", definition.Key ?? definition.Id.ToString("D"))

                    .WithData("MissingKeys", string.Join(", ", missingKeys));

            }

        }



        ValidateContextFieldValues(definition.Key, context);

    }



    private void ValidateContextFieldValues(

        string? hooshvareKey,

        IReadOnlyDictionary<string, string> context)

    {

        var fields = _contextFieldRegistry.GetFields(hooshvareKey) ?? [];

        if (fields.Count == 0)

        {

            return;

        }



        foreach (var field in fields)

        {

            if (!context.TryGetValue(field.Key, out var value) || string.IsNullOrWhiteSpace(value))

            {

                continue;

            }



            if (field.MaxLength is > 0 && value.Length > field.MaxLength.Value)

            {

                throw CreateInvalidContextValue(field.Key);

            }



            switch (field.ValueKind)

            {

                case HooshvareContextFieldKind.Json:

                    if (HooshvareContextSentinels.IsSentinel(value))

                    {

                        break;

                    }



                    try

                    {

                        using var document = JsonDocument.Parse(value);

                    }

                    catch (JsonException)

                    {

                        throw new Volo.Abp.BusinessException(AIHooshvareErrorCodes.InvalidContextJson)

                            .WithData("Key", field.Key);

                    }

                    break;

                case HooshvareContextFieldKind.EntityId:

                    if (!IsValidEntityId(field.Key, value))

                    {

                        throw CreateInvalidContextValue(field.Key);

                    }

                    break;

                case HooshvareContextFieldKind.Enum:

                case HooshvareContextFieldKind.Culture:

                    if (field.AllowedValues is { Count: > 0 }

                        && !field.AllowedValues.Contains(value, GetValueComparer(field.ValueKind)))

                    {

                        throw CreateInvalidContextValue(field.Key);

                    }

                    break;

                case HooshvareContextFieldKind.Boolean:

                    if (!bool.TryParse(value, out _))

                    {

                        throw CreateInvalidContextValue(field.Key);

                    }

                    break;

            }

        }

    }



    private static bool IsValidEntityId(string key, string value)

    {

        if (Guid.TryParse(value, out _))

        {

            return true;

        }



        return string.Equals(key, "versionId", StringComparison.OrdinalIgnoreCase)

            && value.StartsWith("current-draft:", StringComparison.OrdinalIgnoreCase)

            && value.Length > "current-draft:".Length;

    }



    private static StringComparer GetValueComparer(HooshvareContextFieldKind kind) =>

        kind is HooshvareContextFieldKind.Culture or HooshvareContextFieldKind.Enum

            ? StringComparer.OrdinalIgnoreCase

            : StringComparer.Ordinal;



    private static Volo.Abp.BusinessException CreateInvalidContextValue(string key) =>

        new Volo.Abp.BusinessException(AIHooshvareErrorCodes.InvalidContextValue)

            .WithData("Key", key);



    public static List<HooshvareRagCitationDto> MapCitations(

        IReadOnlyList<SufiAIDocumentChunk> chunks,

        int? ragTopK,

        int snippetLength = 400)

    {

        if (chunks.Count == 0)

        {

            return new List<HooshvareRagCitationDto>();

        }



        var limit = ragTopK is > 0 ? Math.Min(ragTopK.Value, chunks.Count) : chunks.Count;

        return chunks

            .Take(limit)

            .Select(chunk => new HooshvareRagCitationDto

            {

                DocumentId = string.IsNullOrWhiteSpace(chunk.SourceId) ? chunk.Id : chunk.SourceId,

                Title = GetChunkMetadataString(chunk, "title", "chunkTitle", "citationLabel")

                    ?? chunk.SourceId,

                SourceName = chunk.SourceName,

                Snippet = TruncateCitationSnippet(chunk.Content, snippetLength),

                Score = chunk.Score

            })

            .ToList();

    }



    private static string? GetChunkMetadataString(SufiAIDocumentChunk chunk, params string[] keys)

    {

        foreach (var key in keys)

        {

            if (chunk.Metadata.TryGetValue(key, out var value) && value != null)

            {

                var text = value.ToString();

                if (!string.IsNullOrWhiteSpace(text))

                {

                    return text;

                }

            }

        }



        return null;

    }



    private static string TruncateCitationSnippet(string content, int maxLength)

    {

        var normalized = content.Replace("\r\n", "\n").Replace('\r', '\n').Trim();

        if (normalized.Length <= maxLength)

        {

            return normalized;

        }



        return normalized[..maxLength].TrimEnd() + "...";

    }



    internal static AIModelRouteSelection CreateChatRouteSelection(

        HooshvareDefinition definition,

        Guid? modelConfigurationId,

        bool requiresToolCalling = false)

    {

        if (modelConfigurationId.HasValue && !definition.AllowUserModelSelection)

        {

            throw new Volo.Abp.BusinessException(AIErrorCodes.ModelRouteNotAllowedForHooshvare)

                .WithData("HooshvareId", definition.Id)

                .WithData("ModelConfigurationId", modelConfigurationId.Value);

        }



        return new AIModelRouteSelection

        {

            ModelConfigurationId = modelConfigurationId,

            AllowedModelConfigurationIds = definition.AllowedModelConfigurationIds,

            RequiresToolCalling = requiresToolCalling

        };

    }



}



public class HooshvareOrchestrationResult

{

    public bool BufferMcpStreamingResponse { get; set; }

    public SufiAIChatRequest Request { get; set; } = new();

    public HooshvareWorkspaceBinding WorkspaceBinding { get; set; } = new();

    public WorkspaceRuntimeConfiguration RuntimeConfiguration { get; set; } = null!;

    public IReadOnlyList<Guid> AllowedModelConfigurationIds { get; set; } = Array.Empty<Guid>();

    public bool UsedRag { get; set; }

    public bool UsedMcp { get; set; }

    public int RetrievedChunkCount { get; set; }

    public HooshvareWebResearchDto WebResearch { get; set; } = new();

    public HooshvareRagSearchDiagnosticsDto RagSearch { get; set; } = new();

    public List<HooshvareRagCitationDto> Citations { get; set; } = new();

    public Guid? ResolvedRagProjectId { get; set; }



    /// <summary>

    /// Workspace the RAG search actually ran against. Differs from <see cref="WorkspaceBinding"/> when the

    /// bound project is indexed by another workspace (for example HelpDesk RagIndexing assignments).

    /// </summary>

    public string? ResolvedRagWorkspaceName { get; set; }

    /// <summary>
    /// sufi-chain#384 slice 5: the agent's stored tool scope for this turn.
    /// <c>null</c> means inherit the user's own rights.
    /// </summary>
    public AgentToolScope? AgentToolScope { get; set; }

    /// <summary>
    /// Effective access level for this turn. <c>null</c> inherits the user's own permissions.
    /// Limited stays here and is not mapped onto <see cref="AgentToolScope"/>.
    /// </summary>
    public string? AgentAccessLevel { get; set; }

    public Guid? LiveAgentRunId { get; set; }

    public List<Guid> RejectedRagProjectIds { get; set; } = new();

    public List<string> AllowedMcpToolNames { get; set; } = new();

    public List<MCPToolResolutionDiagnostic> McpResolutionDiagnostics { get; set; } = new();

    public string? SessionMemory { get; set; }

    public bool SessionMemoryChanged { get; set; }

    public List<HooshvareContextSegmentUsageDto> Segments { get; set; } = new();

}

