using System.Collections.Generic;

using System.Text.Json;

using Microsoft.AspNetCore.Authorization;

using Microsoft.Extensions.DependencyInjection;

using Microsoft.Extensions.Logging;

using Microsoft.SemanticKernel;

using Microsoft.SemanticKernel.ChatCompletion;

using Microsoft.SemanticKernel.Connectors.OpenAI;

using SufiChain.SufiPlatform.Application.Dtos;

using SufiChain.SufiPlatform.Application.Services;

using SufiChain.SufiPlatform.SufiCom.Chat.Usage;

using SufiChain.SufiPlatform.SufiWorks.Ai;

using SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Articles;

using SufiChain.SufiPlatform.SufiWorks.Projects;

using SufiChain.SufiPlatform.SufiWorks.LiveChat.Sessions;

using SufiChain.SufiPlatform.SufiWorks.Ticketing.Tickets;

using SufiChain.SufiPlatform.Calendar.Calendars;

using SufiChain.SufiPlatform.SufiForms.Forms;

using SufiChain.SufiPlatform.SufiForms.Forms.Dtos;

using SufiChain.SufiPlatform.SufiAI;

using SufiChain.SufiPlatform.SufiAI.MCP.Abstractions;

using SufiChain.SufiPlatform.SufiAI.Workspaces;

using SufiChain.SufiPlatform.SufiCom;

using SufiChain.SufiPlatform.SufiCom.Chat.Integration;

using SufiChain.SufiPlatform.SufiCom.Chat.Messages;

using SufiChain.SufiPlatform.SufiCom.Chat.Sessions;

using SufiChain.SufiPlatform.SufiAI.Hooshvare.Agents;

using SufiChain.SufiPlatform.SufiAI.Hooshvare.Features;

using SufiChain.SufiPlatform.SufiAI.Hooshvare.Permissions;

using Volo.Abp;

using Volo.Abp.Authorization;



namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;



[Authorize(AIHooshvarePermissions.Default)]

public partial class HooshvarePlaygroundAppService : SufiApplicationService, IHooshvarePlaygroundAppService

{

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);



    protected IHooshvareDefinitionRepository DefinitionRepository { get; }

    protected IHooshvarePlaygroundSessionStateRepository SessionStateRepository { get; }

    protected IHooshvareImprovementProposalRepository ProposalRepository { get; }

    protected IHooshvareDefinitionOverrideRepository OverrideRepository { get; }

    protected IChatIntegrationService ChatIntegrationService { get; }

    protected IWorkspaceRepository WorkspaceRepository { get; }

    protected IInheritedWorkspaceProjectionSynchronizer InheritedWorkspaceProjectionSynchronizer =>

        LazyServiceProvider.LazyGetRequiredService<IInheritedWorkspaceProjectionSynchronizer>();

    protected IMCPToolRegistry McpToolRegistry { get; }

    protected ISufiAIRagService RagService { get; }

    protected ISufiAIChatService ChatService { get; }

    protected HooshvareRuntimeOrchestrator RuntimeOrchestrator { get; }

    protected HooshvareEffectiveConfigurationResolver EffectiveConfigurationResolver { get; }

    protected IWorkspaceRuntimeConfigurationResolver WorkspaceRuntimeConfigurationResolver { get; }

    protected IAIToolChatExecutor ToolChatExecutor { get; }

    protected IMCPKernelToolRegistrar ToolRegistrar { get; }

    protected HooshvareBusinessLocalizationService BusinessLocalization { get; }

    protected HooshvareChatSessionTitleService SessionTitleService { get; }

    protected IHooshvareRagProjectBindingRepository RagProjectBindingRepository { get; }

    new ILogger<HooshvarePlaygroundAppService> Logger { get; }

    protected IHelpDeskRagProjectCatalogIntegrationService? HelpDeskRagCatalog =>

        LazyServiceProvider.LazyGetService<IHelpDeskRagProjectCatalogIntegrationService>();

    protected IHelpDeskProjectAppService? HelpDeskProjects =>

        LazyServiceProvider.LazyGetService<IHelpDeskProjectAppService>();

    protected IKBArticleAppService? KbArticles =>

        LazyServiceProvider.LazyGetService<IKBArticleAppService>();

    protected IKBArticleVersionAppService? KbVersions =>

        LazyServiceProvider.LazyGetService<IKBArticleVersionAppService>();

    protected ITicketAppService? Tickets =>

        LazyServiceProvider.LazyGetService<ITicketAppService>();

    protected IFormDefinitionAppService? Forms =>

        LazyServiceProvider.LazyGetService<IFormDefinitionAppService>();

    protected ILiveChatSessionAppService? LiveChatSessions =>

        LazyServiceProvider.LazyGetService<ILiveChatSessionAppService>();

    protected IChatSessionAppService? ChatSessions =>

        LazyServiceProvider.LazyGetService<IChatSessionAppService>();

    protected ICalendarCatalogIntegrationService? CalendarCatalog =>

        LazyServiceProvider.LazyGetService<ICalendarCatalogIntegrationService>();



    public HooshvarePlaygroundAppService(

        IHooshvareDefinitionRepository definitionRepository,

        IHooshvarePlaygroundSessionStateRepository sessionStateRepository,

        IHooshvareImprovementProposalRepository proposalRepository,

        IHooshvareDefinitionOverrideRepository overrideRepository,

        IChatIntegrationService chatIntegrationService,

        IWorkspaceRepository workspaceRepository,

        IMCPToolRegistry mcpToolRegistry,

        ISufiAIRagService ragService,

        ISufiAIChatService chatService,

        HooshvareRuntimeOrchestrator runtimeOrchestrator,

        HooshvareEffectiveConfigurationResolver effectiveConfigurationResolver,

        IWorkspaceRuntimeConfigurationResolver workspaceRuntimeConfigurationResolver,

        IAIToolChatExecutor toolChatExecutor,

        IMCPKernelToolRegistrar toolRegistrar,

        HooshvareBusinessLocalizationService businessLocalization,

        HooshvareChatSessionTitleService sessionTitleService,

        IHooshvareRagProjectBindingRepository ragProjectBindingRepository,

        ILogger<HooshvarePlaygroundAppService> logger)

    {

        DefinitionRepository = definitionRepository;

        SessionStateRepository = sessionStateRepository;

        ProposalRepository = proposalRepository;

        OverrideRepository = overrideRepository;

        ChatIntegrationService = chatIntegrationService;

        WorkspaceRepository = workspaceRepository;

        McpToolRegistry = mcpToolRegistry;

        RagService = ragService;

        ChatService = chatService;

        RuntimeOrchestrator = runtimeOrchestrator;

        EffectiveConfigurationResolver = effectiveConfigurationResolver;

        WorkspaceRuntimeConfigurationResolver = workspaceRuntimeConfigurationResolver;

        ToolChatExecutor = toolChatExecutor;

        ToolRegistrar = toolRegistrar;

        BusinessLocalization = businessLocalization;

        SessionTitleService = sessionTitleService;

        RagProjectBindingRepository = ragProjectBindingRepository;

        Logger = logger;

        LocalizationResource = typeof(AIHooshvareResource);

    }



    public virtual async Task<HooshvarePlaygroundDefinitionDto> GetDefinitionAsync(Guid hooshvareId)

    {

        await CheckBaseAccessAsync();

        var definition = await LoadDefinitionAsync(hooshvareId);

        var effective = await EffectiveConfigurationResolver.ResolveAsync(definition);

        var workspaces = await LoadAvailableWorkspacesAsync();

        var tools = await McpToolRegistry.GetCatalogAsync();

        _ragProjectsLoadError = null;

        var ragProjects = await LoadRagProjectsAsync(definition.Id);



        var playgroundEffective = ResolvePlaygroundConfiguration(definition, effective);

        var requiredContextKeys = definition.GetRequiredContextKeys().ToList();

        return new HooshvarePlaygroundDefinitionDto

        {

            Id = definition.Id,

            Key = definition.Key,

            DisplayName = BusinessLocalization.ResolveDisplayName(definition),

            Kind = definition.Kind,

            IsStatic = definition.IsStatic,

            HasActiveOverride = playgroundEffective.HasActiveOverride,

            EffectiveConfiguration = playgroundEffective,

            RequiredContextKeys = requiredContextKeys,

            ContextFields = HooshvarePlaygroundContextFieldMapper.Project(definition.Key, requiredContextKeys),

            AvailableWorkspaces = workspaces

                .OrderBy(workspace => workspace.Name, StringComparer.OrdinalIgnoreCase)

                .Select(MapPlaygroundWorkspace)

                .ToList(),

            AvailableMcpTools = tools

                .OrderBy(tool => tool.Name, StringComparer.Ordinal)

                .Select(tool => new HooshvarePlaygroundMcpToolDto

                {

                    Name = tool.Name,

                    Description = tool.Description,

                    Source = tool.Source,

                    ReadOnly = McpToolReadOnlyIndex.IsReadOnly(tool.Name)

                })

                .ToList(),

            RagProjectsLoadError = _ragProjectsLoadError,

            AvailableRagProjects = ragProjects

                .Select(project => new HooshvarePlaygroundRagProjectDto

                {

                    Id = project.Id,

                    Name = project.Name,

                    Slug = project.Slug,

                    IsActive = project.IsActive,

                    SourceName = project.SourceName,

                    IsRagReady = project.IsRagReady,

                    HasRagIndexingAssignment = project.HasRagIndexingAssignment,

                    RagIndexingHooshvareId = project.RagIndexingHooshvareId,

                    ReadinessMessage = project.ReadinessMessage

                })

                .ToList(),

            IsRagAvailable = await RagService.IsAvailableAsync(),

            AllowUserModelSelection = definition.AllowUserModelSelection,

            AllowedModelConfigurationIds = definition.AllowedModelConfigurationIds?.ToList() ?? []

        };

    }



    private string? _ragProjectsLoadError;

    protected virtual async Task<List<HelpDeskRagProjectDto>> LoadRagProjectsAsync(Guid hooshvareId)

    {

        if (HelpDeskRagCatalog == null)

        {

            return [];

        }



        try

        {

            return await HelpDeskRagCatalog.GetProjectsAsync(hooshvareId);

        }

        catch (Exception exception)

        {

            var code = exception is BusinessException business ? business.Code : null;
            var data = exception is BusinessException businessException
                ? string.Join(", ", businessException.Data.Keys.Cast<object>().Select(key => $"{key}={businessException.Data[key]}"))
                : null;
            _ragProjectsLoadError = ResolveRagProjectsLoadError(code);
            Logger.LogWarning(
                exception,
                "Unable to load HelpDesk RAG projects for hooshvare playground. HooshvareId={HooshvareId} Code={Code} Data={Data}",
                hooshvareId,
                code,
                data);
            return [];

        }

    }

    private string ResolveRagProjectsLoadError(string? code)
    {
        if (!string.IsNullOrWhiteSpace(code))
        {
            var localized = L[code];
            if (!localized.ResourceNotFound && !string.Equals(localized.Value, code, StringComparison.Ordinal))
            {
                return localized.Value;
            }
        }

        return L["Hooshvare:RagProjectsUnavailable"];
    }



    protected virtual async Task<List<HooshvarePlaygroundCatalogItemDto>> LoadHelpDeskProjectCatalogAsync(

        string? filter,

        bool useSlug)

    {

        if (HelpDeskProjects == null)

        {

            return [];

        }



        var result = await HelpDeskProjects.GetListAsync(new GetHelpDeskProjectsInput

        {

            Keyword = filter,

            MaxResultCount = 200

        });



        return result.Items

            .Select(project => new HooshvarePlaygroundCatalogItemDto

            {

                Value = useSlug ? project.Slug : project.Id.ToString("D"),

                Label = string.IsNullOrWhiteSpace(project.Slug)

                    ? project.Name

                    : $"{project.Name} ({project.Slug})"

            })

            .Where(item => !string.IsNullOrWhiteSpace(item.Value))

            .ToList();

    }



    protected virtual async Task<List<HooshvarePlaygroundCatalogItemDto>> LoadArticleCatalogAsync(

        string? projectId,

        string? filter)

    {

        if (KbArticles == null || !Guid.TryParse(projectId, out var parsedProjectId))

        {

            return [];

        }



        var result = await KbArticles.GetListAsync(new GetKBArticlesInput

        {

            ProjectId = parsedProjectId,

            Keyword = filter,

            MaxResultCount = 200

        });



        return result.Items

            .Select(article => new HooshvarePlaygroundCatalogItemDto

            {

                Value = article.Id.ToString("D"),

                Label = string.IsNullOrWhiteSpace(article.LanguageCode)

                    ? article.Title

                    : $"{article.Title} ({article.LanguageCode})"

            })

            .ToList();

    }



    protected virtual async Task<List<HooshvarePlaygroundCatalogItemDto>> LoadVersionCatalogAsync(string? articleId)

    {

        if (KbVersions == null || !Guid.TryParse(articleId, out var parsedArticleId))

        {

            return [];

        }



        var result = await KbVersions.GetVersionsAsync(

            parsedArticleId,

            new PagedAndSortedResultRequestDto

            {

                MaxResultCount = 200

            });



        var items = result.Items

            .Select(version => new HooshvarePlaygroundCatalogItemDto

            {

                Value = version.Id.ToString("D"),

                Label = string.IsNullOrWhiteSpace(version.Title)

                    ? $"v{version.VersionNumber}"

                    : $"v{version.VersionNumber} · {version.Title}"

            })

            .ToList();



        var draftStamp = await ResolveCurrentDraftStampAsync(parsedArticleId);

        items.Insert(0, new HooshvarePlaygroundCatalogItemDto

        {

            Value = $"current-draft:{draftStamp}",

            Label = L["Hooshvare:CurrentDraftVersion"]

        });

        return items;

    }



    protected virtual async Task<List<HooshvarePlaygroundCatalogItemDto>> LoadTicketCatalogAsync(

        string? projectId,

        string? filter)

    {

        if (Tickets == null || !Guid.TryParse(projectId, out var parsedProjectId))

        {

            return [];

        }



        var result = await Tickets.GetListAsync(new GetTicketsInput

        {

            ProjectId = parsedProjectId,

            Keyword = filter,

            MaxResultCount = 200

        });



        return result.Items

            .Select(ticket => new HooshvarePlaygroundCatalogItemDto

            {

                Value = ticket.Id.ToString("D"),

                Label = string.IsNullOrWhiteSpace(ticket.Number)

                    ? ticket.Subject

                    : $"{ticket.Number} · {ticket.Subject}"

            })

            .ToList();

    }



    protected virtual async Task<List<HooshvarePlaygroundCatalogItemDto>> LoadLiveChatSessionCatalogAsync(

        string? projectId,

        string? filter,

        Guid? playgroundSessionId)

    {

        var items = new List<HooshvarePlaygroundCatalogItemDto>();

        if (LiveChatSessions != null && Guid.TryParse(projectId, out var parsedProjectId))

        {

            try

            {

                var result = await LiveChatSessions.GetListAsync(new GetLiveChatSessionsInput

                {

                    ProjectId = parsedProjectId,

                    MaxResultCount = 200

                });



                items.AddRange(result.Items

                    .Select(session => new HooshvarePlaygroundCatalogItemDto

                    {

                        Value = session.ChatSessionId.ToString("D"),

                        Label = FormatLiveChatSessionLabel(session)

                    })

                    .Where(item =>

                        string.IsNullOrWhiteSpace(filter)

                        || item.Label.Contains(filter, StringComparison.OrdinalIgnoreCase)));

            }

            catch (Exception exception)

            {

                Logger.LogWarning(exception, "Unable to load LiveChat sessions for playground context.");

            }

        }



        return await PrependPlaygroundSessionAsync(items, playgroundSessionId, filter);

    }



    private string FormatLiveChatSessionLabel(LiveChatSessionListDto session)

    {

        var visitor = string.IsNullOrWhiteSpace(session.VisitorDisplayName)

            ? session.ChatSessionId.ToString("D")[..8]

            : session.VisitorDisplayName;

        var modeKey = $"Hooshvare:HandoffMode:{session.HandoffMode}";

        var mode = L[modeKey];

        var modeLabel = mode.ResourceNotFound || string.Equals(mode.Value, modeKey, StringComparison.Ordinal)

            ? session.HandoffMode.ToString()

            : mode.Value;

        return $"{visitor} · {modeLabel} · {session.CreationTime:g}";

    }



    protected virtual async Task<List<HooshvarePlaygroundCatalogItemDto>> LoadFormCatalogAsync(string? filter)

    {

        if (Forms == null)

        {

            return [];

        }



        var result = await Forms.GetListAsync(new GetFormDefinitionsInput

        {

            Filter = filter,

            IsActive = true,

            MaxResultCount = 200

        });



        return result.Items

            .Select(form => new HooshvarePlaygroundCatalogItemDto

            {

                Value = form.Key,

                Label = string.IsNullOrWhiteSpace(form.DisplayName)

                    ? form.Name

                    : $"{form.DisplayName} ({form.Key})"

            })

            .Where(item => !string.IsNullOrWhiteSpace(item.Value))

            .ToList();

    }



    protected virtual async Task<List<HooshvarePlaygroundCatalogItemDto>> LoadCalendarCatalogAsync(string? filter)

    {

        if (CalendarCatalog == null)

        {

            return [];

        }



        var calendars = await CalendarCatalog.GetVisibleCalendarsAsync(filter);

        return calendars

            .Select(calendar => new HooshvarePlaygroundCatalogItemDto

            {

                Value = calendar.Id.ToString("D"),

                Label = FormatCalendarLabel(calendar)

            })

            .ToList();

    }



    private string FormatCalendarLabel(CalendarLookupDto calendar)

    {

        var kindKey = $"Hooshvare:CalendarKind:{calendar.Kind}";

        var kind = L[kindKey];

        var parts = new List<string>

        {

            calendar.Name,

            kind.ResourceNotFound || string.Equals(kind.Value, kindKey, StringComparison.Ordinal)

                ? calendar.Kind.ToString()

                : kind.Value

        };

        if (!string.IsNullOrWhiteSpace(calendar.TimeZoneId))

        {

            parts.Add(calendar.TimeZoneId);

        }



        if (calendar.IsDefault)

        {

            parts.Add(L["Hooshvare:AgentDefaultCalendar"]);

        }



        return string.Join(" · ", parts);

    }



    public virtual async Task<List<HooshvarePlaygroundCatalogItemDto>> GetContextCatalogAsync(

        GetHooshvarePlaygroundCatalogInput input)

    {

        await CheckBaseAccessAsync();

        var source = input.Source?.Trim();

        if (string.IsNullOrWhiteSpace(source))

        {

            return [];

        }



        try

        {

            return source switch

            {

                HooshvareContextCatalogSources.HelpDeskProjects =>

                    await LoadHelpDeskProjectCatalogAsync(input.Filter, useSlug: false),

                HooshvareContextCatalogSources.KbArticles =>

                    await LoadArticleCatalogAsync(input.ParentValue, input.Filter),

                HooshvareContextCatalogSources.KbVersions =>

                    await LoadVersionCatalogAsync(input.ParentValue),

                HooshvareContextCatalogSources.Tickets =>

                    await LoadTicketCatalogAsync(input.ParentValue, input.Filter),

                HooshvareContextCatalogSources.LiveChatSessions =>

                    await LoadLiveChatSessionCatalogAsync(

                        input.ParentValue,

                        input.Filter,

                        input.PlaygroundSessionId),

                HooshvareContextCatalogSources.ChatSessions =>

                    await LoadChatSessionCatalogAsync(input.Filter, input.PlaygroundSessionId),

                HooshvareContextCatalogSources.Forms =>

                    await LoadFormCatalogAsync(input.Filter),

                HooshvareContextCatalogSources.Calendars =>

                    await LoadCalendarCatalogAsync(input.Filter),

                _ => []

            };

        }

        catch (Exception exception)

        {

            Logger.LogWarning(

                exception,

                "Unable to load playground context catalog. Source={Source}",

                source);

            return [];

        }

    }



    public virtual async Task<List<HooshvarePlaygroundSessionDto>> GetListAsync(

        GetHooshvarePlaygroundSessionsInput input)

    {

        await CheckBaseAccessAsync();

        var userId = GetRequiredUserId();

        await LoadDefinitionAsync(input.HooshvareId);

        var states = await SessionStateRepository.GetListAsync(input.HooshvareId, userId);

        // #531: one session the user does not own (or that is gone) must not fail the whole list. Those rows are

        // skipped and logged; opening a single session still goes through GetOwnedSessionAsync and is denied.

        var sessions = await HooshvarePlaygroundOwnedSessionList.CollectAsync(

            states.Select(state => state.ChatSessionId),

            input.MaxResultCount,

            ChatIntegrationService.GetOwnedSessionAsync,

            (sessionId, exception) => Logger.LogWarning(

                "Skipped Hooshvare playground session {SessionId} for user {UserId}: {Reason}",

                sessionId,

                userId,

                exception.GetType().Name));



        return sessions.Select(MapSession).ToList();

    }



    public virtual async Task<HooshvarePlaygroundSessionDto> CreateSessionAsync(

        CreateHooshvarePlaygroundSessionInput input)

    {

        await CheckBaseAccessAsync();

        var userId = GetRequiredUserId();

        var definition = await LoadDefinitionAsync(input.HooshvareId);

        var effective = await EffectiveConfigurationResolver.ResolveAsync(definition);

        var session = await ChatIntegrationService.CreateOwnedPlaygroundSessionAsync(

            new CreateOwnedPlaygroundSessionInput

            {

                AssistantId = definition.Id,

                Title = input.Title.IsNullOrWhiteSpace() ? null : input.Title

            });



        var draft = ResolvePlaygroundConfiguration(definition, effective);

        var state = new HooshvarePlaygroundSessionState(

            GuidGenerator.Create(),

            CurrentTenant.Id,

            session.Id,

            definition.Id,

            userId,

            EffectiveConfigurationResolver.Serialize(draft),

            effective.Fingerprint);

        await SessionStateRepository.InsertAsync(state, autoSave: true);

        return MapSession(session);

    }



    public virtual async Task<HooshvarePlaygroundSessionDetailDto> GetSessionAsync(Guid sessionId)

    {

        await CheckBaseAccessAsync();

        var state = await GetOwnedStateAsync(sessionId);

        var session = await ChatIntegrationService.GetOwnedSessionAsync(sessionId);

        var messages = await ChatIntegrationService.GetOwnedMessagesAsync(new GetChatMessageListInput

        {

            SessionId = sessionId,

            MaxResultCount = 1000

        });

        var proposals = await ProposalRepository.GetListAsync(

            sessionId,

            state.HooshvareId,

            state.OwnerUserId);



        var lastPreview = DeserializeOrDefault<HooshvarePlaygroundPreviewResultDto>(state.LastPreviewJson);

        if (lastPreview != null

            && !await AuthorizationService.IsGrantedAsync(AIHooshvarePermissions.ViewRuns))

        {

            lastPreview.Model = null;

            lastPreview.TotalTokens = null;

            lastPreview.InputTokens = null;

            lastPreview.OutputTokens = null;

            lastPreview.Diagnostics = new HooshvarePlaygroundDiagnosticsDto();

        }



        return new HooshvarePlaygroundSessionDetailDto

        {

            Session = MapSession(session),

            Draft = await MapDraftAsync(state),

            Messages = messages.Items

                .OrderBy(message => message.CreationTime)

                .Select(MapMessage)

                .ToList(),

            LastPreview = lastPreview,

            Proposals = proposals.Select(proposal => MapProposal(proposal, state)).ToList()

        };

    }



    public virtual async Task<HooshvarePlaygroundDraftDto> UpdateDraftAsync(

        Guid sessionId,

        UpdateHooshvarePlaygroundDraftInput input)

    {

        await CheckBaseAccessAsync();

        var state = await GetOwnedStateAsync(sessionId);

        var current = EffectiveConfigurationResolver.Deserialize(state.DraftConfigurationJson);

        var normalized = await ValidateConfigurationAsync(input, state.HooshvareId);

        if (!string.Equals(current.SystemPrompt, normalized.SystemPrompt, StringComparison.Ordinal))

        {

            await CheckPolicyAsync(AIHooshvarePermissions.ManagePrompts);

        }

        if (current.WorkspaceId != normalized.WorkspaceId

            || current.Temperature != normalized.Temperature

            || current.UseMcpTools != normalized.UseMcpTools

            || !current.AllowedMcpToolNames.SequenceEqual(normalized.AllowedMcpToolNames)

            || current.UseRag != normalized.UseRag

            || current.UseWebSearch != normalized.UseWebSearch

            || current.WebSearchMaxResults != normalized.WebSearchMaxResults

            || current.WebSearchMaxPagesToFetch != normalized.WebSearchMaxPagesToFetch

            || current.RagTopK != normalized.RagTopK

            || current.RagMinSimilarity != normalized.RagMinSimilarity

            || current.RagArticleExpandMinSimilarity != normalized.RagArticleExpandMinSimilarity

            || current.RagArticleExpandMaxResults != normalized.RagArticleExpandMaxResults

            || !string.Equals(current.RagSourceName, normalized.RagSourceName, StringComparison.Ordinal)

            || current.RagFilterByProjectId != normalized.RagFilterByProjectId

            || !HooshvareRagRuntimeOptionsDefaults.MetadataFiltersEqual(

                current.RagMetadataFilters,

                normalized.RagMetadataFilters)

            || !current.RagProjectIds.SequenceEqual(normalized.RagProjectIds)

            || current.AllowComposerEmoji != normalized.AllowComposerEmoji

            || current.AllowComposerAudio != normalized.AllowComposerAudio

            || current.AllowComposerAttachment != normalized.AllowComposerAttachment

            || current.AllowComposerContext != normalized.AllowComposerContext)

        {

            await CheckPolicyAsync(AIHooshvarePermissions.Edit);

        }

        state.UpdateDraft(

            EffectiveConfigurationResolver.Serialize(normalized),

            state.BaseConfigurationFingerprint);

        await SessionStateRepository.UpdateAsync(state, autoSave: true);

        return await MapDraftAsync(state);

    }



    public virtual async Task<HooshvarePlaygroundPreviewResultDto> SendPreviewAsync(

        Guid sessionId,

        HooshvarePlaygroundPreviewInput input)

    {

        await CheckBaseAccessAsync();

        var state = await GetOwnedStateAsync(sessionId);

        var definition = await LoadDefinitionAsync(state.HooshvareId);

        if (definition.Kind == HooshvareKind.Agent)

        {

            var entitlement = LazyServiceProvider.LazyGetRequiredService<IChatAgentTurnEntitlement>();

            await entitlement.EnsureAgentInPlanAsync();

            await entitlement.EnsureQuotaAsync(sessionId);

        }

        var draft = ResolvePlaygroundConfiguration(

            definition,

            await ValidateConfigurationAsync(

                EffectiveConfigurationResolver.Deserialize(state.DraftConfigurationJson),

                definition.Id));



        var currentMessageId = await ChatIntegrationService.PostOwnedUserMessageAsync(new PostOwnedMessageInput

        {

            SessionId = sessionId,

            Body = input.Message

        });



        var messages = await ChatIntegrationService.GetOwnedMessagesAsync(new GetChatMessageListInput

        {

            SessionId = sessionId,

            MaxResultCount = 1000

        });

        var orderedMessages = messages.Items.OrderBy(message => message.CreationTime).ToList();

        var request = new HooshvareRuntimeRequestDto

        {

            HooshvareId = definition.Id,

            SessionId = sessionId,

            Message = input.Message,

            MetadataJson = await StitchPlaygroundContextAsync(

                definition.Key,

                sessionId,

                input.MetadataJson),

            PersistChatSession = false,

            ModelConfigurationId = input.ModelConfigurationId,
            ReasoningEffort = input.ReasoningEffort,

            ConversationHistory = orderedMessages

                .Where(message => message.Id != currentMessageId)

                .Select(MapHistoryMessage)

                .ToList()

        };

        if (!HooshvareWorkingMemoryTurn.TryTrim(request, maxContextTokens: 200000, hardStopPercent: 95))

        {

            throw new BusinessException(AIHooshvareErrorCodes.ContextHardStop);

        }



        var orchestration = await RuntimeOrchestrator.PrepareRequestAsync(definition, request, draft);

        AgentTurnGovernance.Apply(

            orchestration,

            definition.GetAgentToolScope(),

            await FeatureChecker.GetOrNullAsync(SufiAiHooshvaresFeatures.AgentAccessCeiling));

        var response = orchestration.UsedMcp

            ? await CompleteWithMcpToolsAsync(orchestration, sessionId)

            : await ChatService.CompleteAsync(orchestration.Request);

        var responseContent = response.Content.Length <= HooshvareConsts.MaxPreviewMessageLength

            ? response.Content

            : response.Content[..HooshvareConsts.MaxPreviewMessageLength];



        await ChatIntegrationService.PostOwnedAssistantMessageAsync(new PostOwnedMessageInput

        {

            SessionId = sessionId,

            Body = responseContent

        });



        await SessionTitleService.TrySetFromFirstExchangeAsync(

            sessionId,

            input.Message,

            responseContent,

            ownedSession: true);



        var chatRoute = orchestration.RuntimeConfiguration;

        var contextUsage = BuildContextUsage(

            sessionId,

            orchestration,

            chatRoute.MaxContextTokens,

            response.Usage.InputTokens);

        var fullResult = new HooshvarePlaygroundPreviewResultDto

        {

            Message = responseContent,

            Model = response.ModelId,

            ModelConfigurationId = chatRoute.ModelConfigurationId,

            ModelDisplayName = string.IsNullOrWhiteSpace(chatRoute.ModelConfiguration?.DisplayName)

                ? chatRoute.ModelId

                : chatRoute.ModelConfiguration!.DisplayName,

            TotalTokens = response.Usage.TotalTokens,

            InputTokens = response.Usage.InputTokens,

            OutputTokens = response.Usage.OutputTokens,

            EffectiveConfigurationFingerprint = EffectiveConfigurationResolver.Fingerprint(draft),

            Diagnostics = new HooshvarePlaygroundDiagnosticsDto

            {

                UsedRag = orchestration.UsedRag,

                RetrievedChunkCount = orchestration.RetrievedChunkCount,

                WebResearch = orchestration.WebResearch,

                RagSearch = orchestration.RagSearch,

                ResolvedRagProjectId = orchestration.ResolvedRagProjectId,

                RejectedRagProjectIds = orchestration.RejectedRagProjectIds.ToList(),

                UsedMcp = orchestration.UsedMcp,

                ResolvedMcpToolNames = orchestration.AllowedMcpToolNames.ToList(),

                McpDiagnostics = orchestration.McpResolutionDiagnostics.Select(diagnostic => new HooshvarePlaygroundMcpDiagnosticDto

                    {

                        ToolName = diagnostic.ToolName,

                        Code = diagnostic.Code,

                        Message = diagnostic.Message

                    }).ToList(),

                ContextUsage = contextUsage

            }

        };



        state.SetLastPreview(JsonSerializer.Serialize(fullResult, JsonOptions));

        await SessionStateRepository.UpdateAsync(state, autoSave: true);

        if (definition.Kind == HooshvareKind.Agent && !ChatAgentTurnRecording.CallerRecords)

        {

            await LazyServiceProvider.LazyGetRequiredService<IChatAgentTurnEntitlement>().RecordCompletedTurnAsync(

                sessionId,

                fullResult.InputTokens,

                fullResult.OutputTokens,

                fullResult.TotalTokens,

                fullResult.Model,

                orchestration.WorkspaceBinding.WorkspaceName);

        }

        return await AuthorizationService.IsGrantedAsync(AIHooshvarePermissions.ViewRuns)

            ? fullResult

            : RedactPreview(fullResult);

    }



    [Authorize(AIHooshvarePermissions.ManagePrompts)]

    public virtual async Task<HooshvareImprovementProposalDto> GenerateProposalAsync(

        Guid sessionId,

        GenerateHooshvareImprovementProposalInput input)

    {

        await CheckBaseAccessAsync();

        var state = await GetOwnedStateAsync(sessionId);

        var target = await LoadDefinitionAsync(state.HooshvareId);

        var messages = await ChatIntegrationService.GetOwnedMessagesAsync(new GetChatMessageListInput

        {

            SessionId = sessionId,

            MaxResultCount = 1000

        });

        var selectedIds = input.MessageIds.ToHashSet();

        var availableMessageIds = messages.Items.Select(message => message.Id).ToHashSet();

        if (selectedIds.Any(messageId => !availableMessageIds.Contains(messageId)))

        {

            throw new BusinessException(AIHooshvareErrorCodes.InvalidPlaygroundConfiguration)

                .WithData("MessageIds", "Invalid");

        }



        var selectedTranscript = messages.Items

            .Where(message => selectedIds.Count == 0 || selectedIds.Contains(message.Id))

            .OrderBy(message => message.CreationTime)

            .Select(message => new

            {

                role = MapRole(message.SenderKind),

                content = message.Body

            })

            .ToList();

        var tools = await McpToolRegistry.GetCatalogAsync();

        var workspaces = await LoadAvailableWorkspacesAsync();

        var coach = await DefinitionRepository.FindByKeyAsync(

            PlatformHooshvareKeys.HooshvareCoach,

            tenantId: null)

            ?? throw new BusinessException(AIHooshvareErrorCodes.HooshvareNotFound)

                .WithData("Key", PlatformHooshvareKeys.HooshvareCoach);

        var currentDraft = EffectiveConfigurationResolver.Deserialize(state.DraftConfigurationJson);

        var coachContext = JsonSerializer.Serialize(new

        {

            targetHooshvareId = target.Id,

            targetKind = target.Kind.ToString(),

            targetSourceModule = target.SourceModule,

            targetPurpose = target.Purpose,

            requiredContextKeys = target.GetRequiredContextKeys(),

            currentDraft,

            baseFingerprint = state.BaseConfigurationFingerprint,

            transcript = selectedTranscript,

            diagnostics = await AuthorizationService.IsGrantedAsync(AIHooshvarePermissions.ViewRuns)

                ? DeserializeOrDefault<HooshvarePlaygroundPreviewResultDto>(state.LastPreviewJson)?.Diagnostics

                : null,

            availableWorkspaces = workspaces.Where(workspace => workspace.IsActive).Select(workspace => new

            {

                workspace.Id,

                workspace.Name,

                workspace.Model,

                workspace.IsInherited

            }),

            availableMcpTools = tools.Select(tool => new { tool.Name, tool.Description, tool.Source }),

            ragAvailable = await RagService.IsAvailableAsync()

        }, JsonOptions);

        var coachOrchestration = await RuntimeOrchestrator.PrepareRequestAsync(

            coach,

            new HooshvareRuntimeRequestDto

            {

                HooshvareId = coach.Id,

                Message = coachContext,

                PersistChatSession = false

            },

            new HooshvareEditableConfigurationDto

            {

                SystemPrompt = coach.SystemPrompt,

                WorkspaceId = currentDraft.WorkspaceId,

                Temperature = 0.2f,

                UseMcpTools = false,

                AllowedMcpToolNames = new List<string>(),

                UseRag = false

            });

        var coachResponse = await ChatService.CompleteAsync(coachOrchestration.Request);

        var coachProposal = ParseCoachProposal(coachResponse.Content);

        var proposed = await ValidateConfigurationAsync(coachProposal.Configuration, target.Id);

        ValidateCoachToolOwnership(target, currentDraft, proposed);

        var proposal = new HooshvareImprovementProposal(

            GuidGenerator.Create(),

            CurrentTenant.Id,

            sessionId,

            target.Id,

            state.OwnerUserId,

            state.BaseConfigurationFingerprint,

            EffectiveConfigurationResolver.Serialize(proposed),

            coachProposal.Rationale);

        await ProposalRepository.InsertAsync(proposal, autoSave: true);

        return MapProposal(proposal, state);

    }



    [Authorize(AIHooshvarePermissions.ManagePrompts)]

    public virtual async Task<HooshvareImprovementProposalDto> ReviewProposalAsync(

        Guid proposalId,

        ReviewHooshvareImprovementProposalInput input)

    {

        await CheckBaseAccessAsync();

        var proposal = await GetOwnedProposalAsync(proposalId);

        if (input.Approved)

        {

            proposal.MarkReviewed(GetRequiredUserId(), Clock.Now);

        }

        else

        {

            proposal.Reject(GetRequiredUserId(), Clock.Now);

        }



        await ProposalRepository.UpdateAsync(proposal, autoSave: true);

        var state = await GetOwnedStateAsync(proposal.ChatSessionId);

        return MapProposal(proposal, state);

    }



    [Authorize(AIHooshvarePermissions.ManagePrompts)]

    public virtual async Task<HooshvareEffectiveConfigurationDto> ApplyProposalAsync(

        Guid proposalId,

        ApplyHooshvareImprovementProposalInput input)

    {

        await CheckBaseAccessAsync();

        var proposal = await GetOwnedProposalAsync(proposalId);

        if (proposal.Status != HooshvareImprovementProposalStatus.Reviewed)

        {

            throw new BusinessException(AIHooshvareErrorCodes.ProposalNotReviewed);

        }



        var definition = await LoadDefinitionAsync(proposal.HooshvareId);

        var currentEffective = await EffectiveConfigurationResolver.ResolveAsync(definition);

        if (!string.Equals(input.ExpectedBaseFingerprint, proposal.BaseConfigurationFingerprint, StringComparison.Ordinal)

            || !string.Equals(currentEffective.Fingerprint, proposal.BaseConfigurationFingerprint, StringComparison.Ordinal))

        {

            throw new BusinessException(AIHooshvareErrorCodes.StaleProposal)

                .WithData("Expected", proposal.BaseConfigurationFingerprint)

                .WithData("Actual", currentEffective.Fingerprint);

        }



        var proposed = await ValidateConfigurationAsync(

            EffectiveConfigurationResolver.Deserialize(proposal.ProposedConfigurationJson),

            definition.Id);

        if (currentEffective.WorkspaceId != proposed.WorkspaceId

            || currentEffective.Temperature != proposed.Temperature

            || currentEffective.UseMcpTools != proposed.UseMcpTools

            || !currentEffective.AllowedMcpToolNames.SequenceEqual(proposed.AllowedMcpToolNames)

            || currentEffective.UseRag != proposed.UseRag

            || currentEffective.UseWebSearch != proposed.UseWebSearch

            || currentEffective.WebSearchMaxResults != proposed.WebSearchMaxResults

            || currentEffective.WebSearchMaxPagesToFetch != proposed.WebSearchMaxPagesToFetch

            || currentEffective.RagTopK != proposed.RagTopK

            || currentEffective.RagMinSimilarity != proposed.RagMinSimilarity

            || currentEffective.RagArticleExpandMinSimilarity != proposed.RagArticleExpandMinSimilarity

            || currentEffective.RagArticleExpandMaxResults != proposed.RagArticleExpandMaxResults

            || !string.Equals(currentEffective.RagSourceName, proposed.RagSourceName, StringComparison.Ordinal)

            || currentEffective.RagFilterByProjectId != proposed.RagFilterByProjectId

            || !HooshvareRagRuntimeOptionsDefaults.MetadataFiltersEqual(

                currentEffective.RagMetadataFilters,

                proposed.RagMetadataFilters)

            || !currentEffective.RagProjectIds.SequenceEqual(proposed.RagProjectIds)

            || currentEffective.AllowComposerEmoji != proposed.AllowComposerEmoji

            || currentEffective.AllowComposerAudio != proposed.AllowComposerAudio

            || currentEffective.AllowComposerAttachment != proposed.AllowComposerAttachment

            || currentEffective.AllowComposerContext != proposed.AllowComposerContext)

        {

            await CheckPolicyAsync(AIHooshvarePermissions.Edit);

        }



        await SynchronizeRagProjectBindingsAsync(
            definition.Id,
            HooshvareRagSourceNames.IsHooshvareKnowledgeBase(proposed.RagSourceName)
                ? []
                : proposed.RagProjectIds);

        if (definition.IsStatic)

        {

            var seedConfigurationFingerprint = EffectiveConfigurationResolver.Fingerprint(

                EffectiveConfigurationResolver.FromDefinition(definition));

            var definitionOverride = await OverrideRepository.FindByHooshvareAsync(definition.Id);

            if (definitionOverride == null)

            {

                definitionOverride = new HooshvareDefinitionOverride(

                    GuidGenerator.Create(),

                    CurrentTenant.Id,

                    definition.Id,

                    EffectiveConfigurationResolver.Serialize(proposed),

                    definition.EntityVersion,

                    seedConfigurationFingerprint);

                await OverrideRepository.InsertAsync(definitionOverride, autoSave: true);

            }

            else

            {

                definitionOverride.SetConfiguration(

                    EffectiveConfigurationResolver.Serialize(proposed),

                    definition.EntityVersion,

                    seedConfigurationFingerprint);

                await OverrideRepository.UpdateAsync(definitionOverride, autoSave: true);

            }

        }

        else

        {

            definition.SetWorkspaceId(proposed.WorkspaceId);

            if (!string.Equals(definition.SystemPrompt, proposed.SystemPrompt, StringComparison.Ordinal))

            {

                definition.SetPrompt(proposed.SystemPrompt);

            }

            definition.SetRuntimeOptions(HooshvareRagRuntimeOptionsDefaults.ApplyProjectRagDefaults(

                new HooshvareRuntimeOptions

                {

                    Temperature = proposed.Temperature,

                    UseMcpTools = proposed.UseMcpTools,

                    AllowedMcpToolNames = proposed.AllowedMcpToolNames.ToList(),

                    UseRag = proposed.UseRag,

                    UseWebSearch = proposed.UseWebSearch,

                    WebSearchMaxResults = proposed.WebSearchMaxResults,

                    WebSearchMaxPagesToFetch = proposed.WebSearchMaxPagesToFetch,

                    RagTopK = proposed.RagTopK,

                    RagMinSimilarity = proposed.RagMinSimilarity,

                    RagArticleExpandMinSimilarity = proposed.RagArticleExpandMinSimilarity,

                    RagArticleExpandMaxResults = proposed.RagArticleExpandMaxResults,

                    RagSourceName = proposed.RagSourceName,

                    RagMetadataFilters = HooshvareRagRuntimeOptionsDefaults.NormalizeMetadataFilters(

                        proposed.RagMetadataFilters),

                    RagFilterByProjectId = proposed.RagFilterByProjectId,

                    AllowComposerEmoji = proposed.AllowComposerEmoji,

                    AllowComposerAudio = proposed.AllowComposerAudio,

                    AllowComposerAttachment = proposed.AllowComposerAttachment,

                    AllowComposerContext = proposed.AllowComposerContext

                },

                proposed.RagProjectIds));

            await DefinitionRepository.UpdateAsync(definition, autoSave: true);

        }



        proposal.MarkApplied(GetRequiredUserId(), Clock.Now);

        await ProposalRepository.UpdateAsync(proposal, autoSave: true);

        return await EffectiveConfigurationResolver.ResolveAsync(definition);

    }



    [Authorize(AIHooshvarePermissions.ManagePrompts)]

    public virtual async Task RemoveOverrideAsync(Guid hooshvareId)

    {

        await CheckBaseAccessAsync();

        var definition = await LoadDefinitionAsync(hooshvareId);

        if (!definition.IsStatic)

        {

            return;

        }



        var definitionOverride = await OverrideRepository.FindByHooshvareAsync(hooshvareId);

        if (definitionOverride != null)

        {

            await OverrideRepository.HardDeleteByHooshvareAsync(hooshvareId, CurrentTenant.Id);

        }

    }



    protected virtual async Task CheckBaseAccessAsync()

    {

        await CheckPolicyAsync(AIHooshvarePermissions.Use);

    }



    protected virtual async Task SynchronizeRagProjectBindingsAsync(

        Guid hooshvareId,

        IReadOnlyCollection<Guid> projectIds)

    {

        var desired = projectIds

            .Where(projectId => projectId != Guid.Empty)

            .ToHashSet();

        var existing = await RagProjectBindingRepository.GetListByHooshvareAsync(

            hooshvareId,

            HooshvareRagSourceNames.HelpDeskKnowledgeBase,

            includeDisabled: true);



        foreach (var binding in existing)

        {

            if (desired.Contains(binding.ProjectId))

            {

                binding.Enable();

                await RagProjectBindingRepository.UpdateAsync(binding);

            }

            else

            {

                await RagProjectBindingRepository.DeleteAsync(binding);

            }

        }



        var existingProjectIds = existing

            .Where(binding => desired.Contains(binding.ProjectId))

            .Select(binding => binding.ProjectId)

            .ToHashSet();

        foreach (var projectId in desired.Except(existingProjectIds))

        {

            await RagProjectBindingRepository.InsertAsync(

                new HooshvareRagProjectBinding(

                    GuidGenerator.Create(),

                    CurrentTenant.Id,

                    hooshvareId,

                    projectId,

                    HooshvareRagSourceNames.HelpDeskKnowledgeBase));

        }



        LazyServiceProvider.LazyGetService<IHooshvareRagProjectBindingListCache>()

            ?.Invalidate(CurrentTenant.Id, hooshvareId);

    }



    protected virtual async Task<HooshvareDefinition> LoadDefinitionAsync(Guid hooshvareId)

    {

        var definition = await DefinitionRepository.FindByIdAsync(hooshvareId);

        if (definition == null

            || definition.IsDeleted

            || definition.TenantId != CurrentTenant.Id

            || PlatformHooshvareKeys.IsHiddenFromAdminCatalog(definition.Key))

        {

            throw new BusinessException(AIHooshvareErrorCodes.HooshvareNotFound)

                .WithData("Id", hooshvareId);

        }



        return definition;

    }



    protected virtual async Task<HooshvarePlaygroundSessionState> GetOwnedStateAsync(Guid sessionId)

    {

        await ChatIntegrationService.GetOwnedSessionAsync(sessionId);

        var state = await SessionStateRepository.FindBySessionAsync(sessionId, GetRequiredUserId());

        return state ?? throw new BusinessException(AIHooshvareErrorCodes.PlaygroundSessionNotFound)

            .WithData("SessionId", sessionId);

    }



    protected virtual async Task<HooshvareImprovementProposal> GetOwnedProposalAsync(Guid proposalId)

    {

        var proposal = await ProposalRepository.FindByIdAsync(proposalId, GetRequiredUserId());

        return proposal ?? throw new BusinessException(AIHooshvareErrorCodes.ProposalNotFound)

            .WithData("ProposalId", proposalId);

    }



    protected virtual async Task<HooshvareEditableConfigurationDto> ValidateConfigurationAsync(

        HooshvareEditableConfigurationDto configuration,

        Guid? hooshvareId = null)

    {

        var normalized = EffectiveConfigurationResolver.Normalize(configuration);

        if (HooshvareRagSourceNames.IsHooshvareKnowledgeBase(normalized.RagSourceName))

        {

            normalized.RagProjectIds.Clear();

        }



        if (normalized.SystemPrompt.IsNullOrWhiteSpace()

            || normalized.SystemPrompt.Length > HooshvareConsts.MaxSystemPromptLength

            || normalized.WorkspaceId == Guid.Empty

            || normalized.Temperature is < 0 or > 2

            || normalized.WebSearchMaxResults is < 1 or > 10

            || normalized.WebSearchMaxPagesToFetch is < 0 or > 5

            || normalized.RagTopK is < 1 or > 100

            || normalized.RagMinSimilarity is < 0 or > 1

            || normalized.RagArticleExpandMinSimilarity is < 0 or > 1

            || normalized.RagArticleExpandMaxResults is < 1 or > 50

            || (normalized.RagSourceName?.Length ?? 0) > 128)

        {

            throw new BusinessException(AIHooshvareErrorCodes.InvalidPlaygroundConfiguration);

        }



        var workspace = await WorkspaceRepository.FindAsync(normalized.WorkspaceId);

        if (workspace == null || !workspace.IsActive)

        {

            throw new BusinessException(AIHooshvareErrorCodes.WorkspaceNotFound)

                .WithData("WorkspaceId", normalized.WorkspaceId);

        }



        if (normalized.UseRag && !await RagService.IsAvailableAsync())

        {

            throw new BusinessException(AIHooshvareErrorCodes.InvalidPlaygroundConfiguration)

                .WithData("Rag", "Unavailable");

        }



        if (normalized.UseRag && normalized.RagProjectIds.Count > 0)

        {

            if (!hooshvareId.HasValue || HelpDeskRagCatalog == null)

            {

                throw new BusinessException(AIHooshvareErrorCodes.InvalidPlaygroundConfiguration)

                    .WithData("RagProjects", "Unavailable");

            }



            var validation = await HelpDeskRagCatalog.ValidateAsync(

                hooshvareId.Value,

                normalized.RagProjectIds.ToList());

            if (!validation.IsValid)

            {

                throw new BusinessException(AIHooshvareErrorCodes.InvalidPlaygroundConfiguration)

                    .WithData(

                        "RagProjects",

                        string.Join(",", validation.InvalidProjects.Select(project => project.ProjectId)));

            }

        }



        if (normalized.UseMcpTools)

        {

            var catalog = await McpToolRegistry.GetCatalogAsync();

            var availableNames = catalog.Select(tool => tool.Name).ToHashSet(StringComparer.Ordinal);

            var unavailable = normalized.AllowedMcpToolNames

                .Where(name => !availableNames.Contains(name))

                .ToList();

            if (unavailable.Count > 0)

            {

                throw new BusinessException(AIHooshvareErrorCodes.InvalidPlaygroundConfiguration)

                    .WithData("UnavailableMcpTools", string.Join(",", unavailable));

            }

        }

        else

        {

            normalized.AllowedMcpToolNames.Clear();

        }



        return normalized;

    }



    protected virtual async Task<HooshvarePlaygroundDraftDto> MapDraftAsync(

        HooshvarePlaygroundSessionState state)

    {

        var definition = await LoadDefinitionAsync(state.HooshvareId);

        var configuration = ResolvePlaygroundConfiguration(

            definition,

            EffectiveConfigurationResolver.Deserialize(state.DraftConfigurationJson));

        var workspace = await WorkspaceRepository.GetAsync(configuration.WorkspaceId);

        return new HooshvarePlaygroundDraftDto

        {

            SystemPrompt = configuration.SystemPrompt,

            WorkspaceId = configuration.WorkspaceId,

            WorkspaceName = workspace.Name,

            Temperature = configuration.Temperature,

            UseMcpTools = configuration.UseMcpTools,

            AllowedMcpToolNames = configuration.AllowedMcpToolNames.ToList(),

            UseRag = configuration.UseRag,

            UseWebSearch = configuration.UseWebSearch,

            WebSearchMaxResults = configuration.WebSearchMaxResults,

            WebSearchMaxPagesToFetch = configuration.WebSearchMaxPagesToFetch,

            RagTopK = configuration.RagTopK,

            RagMinSimilarity = configuration.RagMinSimilarity,

            RagArticleExpandMinSimilarity = configuration.RagArticleExpandMinSimilarity,

            RagArticleExpandMaxResults = configuration.RagArticleExpandMaxResults,

            RagSourceName = configuration.RagSourceName,

            RagFilterByProjectId = configuration.RagFilterByProjectId,

            RagMetadataFilters = HooshvareRagRuntimeOptionsDefaults.NormalizeMetadataFilters(

                configuration.RagMetadataFilters),

            RagProjectIds = configuration.RagProjectIds.ToList(),

            AllowComposerEmoji = configuration.AllowComposerEmoji,

            AllowComposerAudio = configuration.AllowComposerAudio,

            AllowComposerAttachment = configuration.AllowComposerAttachment,

            AllowComposerContext = configuration.AllowComposerContext,

            BaseConfigurationFingerprint = state.BaseConfigurationFingerprint

        };

    }



    protected virtual HooshvareEffectiveConfigurationDto ResolvePlaygroundConfiguration(

        HooshvareDefinition definition,

        HooshvareEffectiveConfigurationDto configuration)

    {

        var resolved = ResolvePlaygroundConfiguration(

            definition,

            (HooshvareEditableConfigurationDto)configuration);

        return new HooshvareEffectiveConfigurationDto

        {

            SystemPrompt = resolved.SystemPrompt,

            WorkspaceId = resolved.WorkspaceId,

            WorkspaceName = configuration.WorkspaceName,

            Temperature = resolved.Temperature,

            UseMcpTools = resolved.UseMcpTools,

            AllowedMcpToolNames = resolved.AllowedMcpToolNames.ToList(),

            UseRag = resolved.UseRag,

            UseWebSearch = resolved.UseWebSearch,

            WebSearchMaxResults = resolved.WebSearchMaxResults,

            WebSearchMaxPagesToFetch = resolved.WebSearchMaxPagesToFetch,

            RagTopK = resolved.RagTopK,

            RagMinSimilarity = resolved.RagMinSimilarity,

            RagArticleExpandMinSimilarity = resolved.RagArticleExpandMinSimilarity,

            RagArticleExpandMaxResults = resolved.RagArticleExpandMaxResults,

            RagSourceName = resolved.RagSourceName,

            RagFilterByProjectId = resolved.RagFilterByProjectId,

            RagMetadataFilters = HooshvareRagRuntimeOptionsDefaults.NormalizeMetadataFilters(

                resolved.RagMetadataFilters),

            RagProjectIds = resolved.RagProjectIds.ToList(),

            AllowComposerEmoji = resolved.AllowComposerEmoji,

            AllowComposerAudio = resolved.AllowComposerAudio,

            AllowComposerAttachment = resolved.AllowComposerAttachment,

            AllowComposerContext = resolved.AllowComposerContext,

            Fingerprint = configuration.Fingerprint,

            PromptVersion = configuration.PromptVersion,

            EntityVersion = configuration.EntityVersion,

            HasActiveOverride = configuration.HasActiveOverride,

            IsSeedStale = configuration.IsSeedStale

        };

    }



    protected virtual HooshvareEditableConfigurationDto ResolvePlaygroundConfiguration(

        HooshvareDefinition definition,

        HooshvareEditableConfigurationDto configuration)

    {

        var normalized = EffectiveConfigurationResolver.Normalize(configuration);

        normalized.SystemPrompt = BusinessLocalization.ResolveText(

            definition.LocalizationResourceName,

            normalized.SystemPrompt);

        return normalized;

    }



    protected virtual HooshvareImprovementProposalDto MapProposal(

        HooshvareImprovementProposal proposal,

        HooshvarePlaygroundSessionState state)

    {

        var current = EffectiveConfigurationResolver.Deserialize(state.DraftConfigurationJson);

        var proposed = EffectiveConfigurationResolver.Deserialize(proposal.ProposedConfigurationJson);

        return new HooshvareImprovementProposalDto

        {

            Id = proposal.Id,

            SessionId = proposal.ChatSessionId,

            HooshvareId = proposal.HooshvareId,

            BaseFingerprint = proposal.BaseConfigurationFingerprint,

            ProposedConfiguration = proposed,

            Rationale = proposal.Rationale,

            Status = proposal.Status,

            CreationTime = proposal.CreationTime,

            ReviewedTime = proposal.ReviewedTime,

            AppliedTime = proposal.AppliedTime,

            Diffs = BuildDiffs(current, proposed)

        };

    }



    protected virtual List<HooshvareConfigurationDiffDto> BuildDiffs(

        HooshvareEditableConfigurationDto current,

        HooshvareEditableConfigurationDto proposed)

    {

        var diffs = new List<HooshvareConfigurationDiffDto>();

        AddDiff(diffs, nameof(current.SystemPrompt), current.SystemPrompt, proposed.SystemPrompt);

        AddDiff(diffs, nameof(current.WorkspaceId), current.WorkspaceId.ToString(), proposed.WorkspaceId.ToString());

        AddDiff(diffs, nameof(current.Temperature), current.Temperature?.ToString(), proposed.Temperature?.ToString());

        AddDiff(diffs, nameof(current.UseMcpTools), current.UseMcpTools.ToString(), proposed.UseMcpTools.ToString());

        AddDiff(

            diffs,

            nameof(current.AllowedMcpToolNames),

            string.Join(", ", current.AllowedMcpToolNames),

            string.Join(", ", proposed.AllowedMcpToolNames));

        AddDiff(diffs, nameof(current.UseRag), current.UseRag.ToString(), proposed.UseRag.ToString());

        AddDiff(diffs, nameof(current.UseWebSearch), current.UseWebSearch.ToString(), proposed.UseWebSearch.ToString());

        AddDiff(diffs, nameof(current.WebSearchMaxResults), current.WebSearchMaxResults?.ToString(), proposed.WebSearchMaxResults?.ToString());

        AddDiff(diffs, nameof(current.WebSearchMaxPagesToFetch), current.WebSearchMaxPagesToFetch?.ToString(), proposed.WebSearchMaxPagesToFetch?.ToString());

        AddDiff(diffs, nameof(current.RagTopK), current.RagTopK?.ToString(), proposed.RagTopK?.ToString());

        AddDiff(diffs, nameof(current.RagMinSimilarity), current.RagMinSimilarity?.ToString(), proposed.RagMinSimilarity?.ToString());

        AddDiff(diffs, nameof(current.RagArticleExpandMinSimilarity), current.RagArticleExpandMinSimilarity?.ToString(), proposed.RagArticleExpandMinSimilarity?.ToString());

        AddDiff(diffs, nameof(current.RagArticleExpandMaxResults), current.RagArticleExpandMaxResults?.ToString(), proposed.RagArticleExpandMaxResults?.ToString());

        AddDiff(
            diffs,
            nameof(current.RagSourceName),
            BusinessLocalization.ResolveRagSourceDisplayName(HooshvareRagSourceNames.Normalize(current.RagSourceName)),
            BusinessLocalization.ResolveRagSourceDisplayName(HooshvareRagSourceNames.Normalize(proposed.RagSourceName)));

        AddDiff(diffs, nameof(current.RagFilterByProjectId), current.RagFilterByProjectId.ToString(), proposed.RagFilterByProjectId.ToString());

        AddDiff(

            diffs,

            nameof(current.RagMetadataFilters),

            HooshvareRagRuntimeOptionsDefaults.FormatMetadataFiltersJson(current.RagMetadataFilters),

            HooshvareRagRuntimeOptionsDefaults.FormatMetadataFiltersJson(proposed.RagMetadataFilters));

        AddDiff(

            diffs,

            nameof(current.RagProjectIds),

            string.Join(", ", current.RagProjectIds),

            string.Join(", ", proposed.RagProjectIds));

        AddDiff(diffs, nameof(current.AllowComposerEmoji), current.AllowComposerEmoji.ToString(), proposed.AllowComposerEmoji.ToString());

        AddDiff(diffs, nameof(current.AllowComposerAudio), current.AllowComposerAudio.ToString(), proposed.AllowComposerAudio.ToString());

        AddDiff(diffs, nameof(current.AllowComposerAttachment), current.AllowComposerAttachment.ToString(), proposed.AllowComposerAttachment.ToString());

        AddDiff(diffs, nameof(current.AllowComposerContext), current.AllowComposerContext.ToString(), proposed.AllowComposerContext.ToString());

        return diffs;

    }



    protected virtual async Task<SufiAIChatResponse> CompleteWithMcpToolsAsync(

        HooshvareOrchestrationResult orchestration,

        Guid? sessionId = null)

    {

        var agentScope = orchestration.AgentToolScope;

        var runtimeConfiguration = await WorkspaceRuntimeConfigurationResolver.ResolveAsync(

            orchestration.WorkspaceBinding.WorkspaceId,

            AICapabilityType.ChatCompletion,

            new AIModelRouteSelection

            {

                ModelConfigurationId = orchestration.Request.ModelConfigurationId,

                AllowedModelConfigurationIds = orchestration.AllowedModelConfigurationIds,

                RequiresToolCalling = true

            });

        var history = new ChatHistory();

        if (!orchestration.Request.SystemPrompt.IsNullOrWhiteSpace())

        {

            history.AddSystemMessage(orchestration.Request.SystemPrompt);

        }

        foreach (var message in orchestration.Request.Messages)

        {

            history.AddMessage(

                string.Equals(message.Role, SufiAIChatRoles.Assistant, StringComparison.OrdinalIgnoreCase)

                    ? AuthorRole.Assistant

                    : string.Equals(message.Role, SufiAIChatRoles.System, StringComparison.OrdinalIgnoreCase)

                        ? AuthorRole.System

                        : AuthorRole.User,

                message.Content);

        }



        AIToolChatExecutionResult executed;

        try

        {

            executed = await ToolChatExecutor.ExecuteAsync(new AIToolChatExecutionRequest

            {

                Configuration = runtimeConfiguration,

                History = history,

                ExecutionSettings = new OpenAIPromptExecutionSettings

                {

                    Temperature = orchestration.Request.Temperature,

                    ToolCallBehavior = ToolCallBehavior.AutoInvokeKernelFunctions

                },

                RequiresToolCalling = true,

                ConfigureKernelAsync = (kernel, cancellationToken) => ToolRegistrar.RegisterToolsAsync(

                    kernel,

                    new WorkspaceContext

                    {

                        WorkspaceName = orchestration.WorkspaceBinding.WorkspaceName,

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

                        Metadata = AgentTurnGovernance.MetadataFor(orchestration.AgentAccessLevel)

                    },

                    orchestration.AllowedMcpToolNames,

                    cancellationToken)

            });

        }

        catch (Exception exception) when (IsSanitizableMcpProviderException(exception))

        {

            Logger.LogWarning(

                exception,

                "Playground MCP provider response could not be processed. WorkspaceId={WorkspaceId}, WorkspaceName={WorkspaceName}, Provider={Provider}, Model={Model}, ApiMode={ApiMode}",

                runtimeConfiguration.Workspace.Id,

                runtimeConfiguration.Workspace.Name,

                runtimeConfiguration.Provider,

                runtimeConfiguration.ModelId,

                runtimeConfiguration.OpenAIApiMode);

            throw CreateMcpProviderResponseException(runtimeConfiguration);

        }



        if (string.IsNullOrWhiteSpace(executed.Response.Content))

        {

            Logger.LogWarning(

                "Playground MCP provider returned an empty response. WorkspaceId={WorkspaceId}, WorkspaceName={WorkspaceName}, Provider={Provider}, Model={Model}, ApiMode={ApiMode}",

                runtimeConfiguration.Workspace.Id,

                runtimeConfiguration.Workspace.Name,

                runtimeConfiguration.Provider,

                runtimeConfiguration.ModelId,

                runtimeConfiguration.OpenAIApiMode);

            throw CreateMcpProviderResponseException(runtimeConfiguration);

        }



        return new SufiAIChatResponse

        {

            Content = executed.Response.Content,

            ModelId = executed.Response.ModelId ?? runtimeConfiguration.ModelId,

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



    protected virtual BusinessException CreateMcpProviderResponseException(

        WorkspaceRuntimeConfiguration configuration)

    {

        var exception = new BusinessException(AIHooshvareErrorCodes.McpProviderResponseInvalid);

        exception

            .WithData("Provider", configuration.Provider.ToString())

            .WithData("ModelId", configuration.ModelId)

            .WithData("ApiMode", configuration.OpenAIApiMode.ToString());

        return exception;

    }



    protected virtual HooshvareContextUsageDto BuildContextUsage(

        Guid sessionId,

        HooshvareOrchestrationResult orchestration,

        int maxContextTokens,

        int? reportedInputTokens)

    {

        var segments = orchestration.Segments.Select(segment => new HooshvareContextSegmentUsageDto

        {

            Key = segment.Key,

            DisplayName = segment.DisplayName,

            EstimatedTokens = segment.EstimatedTokens,

            SortOrder = segment.SortOrder

        }).ToList();

        var usedTokens = reportedInputTokens ?? segments.Sum(segment => segment.EstimatedTokens);

        var maximum = maxContextTokens <= 0 ? 200000 : maxContextTokens;

        foreach (var segment in segments)

        {

            segment.Percent = Math.Round(segment.EstimatedTokens * 100m / maximum, 2);

        }



        return new HooshvareContextUsageDto

        {

            SessionId = sessionId,

            UsedTokens = usedTokens,

            MaxContextTokens = maximum,

            UsedPercent = Math.Round(usedTokens * 100m / maximum, 2),

            Segments = segments

        };

    }



    protected virtual CoachProposalModel ParseCoachProposal(string content)

    {

        try

        {

            var normalized = content.Trim();

            if (normalized.StartsWith("```", StringComparison.Ordinal))

            {

                normalized = normalized

                    .Replace("```json", string.Empty, StringComparison.OrdinalIgnoreCase)

                    .Replace("```", string.Empty, StringComparison.Ordinal)

                    .Trim();

            }



            using var document = JsonDocument.Parse(normalized);

            ValidateCoachProposalSchema(document.RootElement);

            var proposal = JsonSerializer.Deserialize<CoachProposalModel>(normalized, JsonOptions);

            if (proposal == null

                || proposal.SchemaVersion != CoachProposalModel.CurrentSchemaVersion

                || proposal.Configuration == null

                || proposal.Rationale.IsNullOrWhiteSpace())

            {

                throw new JsonException();

            }

            return proposal;

        }

        catch (JsonException exception)

        {

            throw new BusinessException(AIHooshvareErrorCodes.InvalidCoachProposal)

                .WithData("Message", exception.Message);

        }

    }



    protected virtual void ValidateCoachProposalSchema(JsonElement root)

    {

        if (root.ValueKind != JsonValueKind.Object)

        {

            throw new JsonException();

        }



        var rootProperties = root.EnumerateObject()

            .Select(property => property.Name)

            .ToHashSet(StringComparer.Ordinal);

        if (!rootProperties.SetEquals(new[] { "schemaVersion", "configuration", "rationale" })

            || !root.TryGetProperty("configuration", out var configuration)

            || configuration.ValueKind != JsonValueKind.Object)

        {

            throw new JsonException();

        }



        var configurationProperties = configuration.EnumerateObject()

            .Select(property => property.Name)

            .ToHashSet(StringComparer.Ordinal);

        if (!configurationProperties.SetEquals(

                new[]

                {

                    "systemPrompt",

                    "workspaceId",

                    "temperature",

                    "useMcpTools",

                    "allowedMcpToolNames",

                    "useRag",

                    "ragTopK",

                    "ragProjectIds"

                }))

        {

            throw new JsonException();

        }

    }



    protected virtual void ValidateCoachToolOwnership(

        HooshvareDefinition target,

        HooshvareEditableConfigurationDto currentDraft,

        HooshvareEditableConfigurationDto proposed)

    {

        if (!proposed.UseMcpTools)

        {

            return;

        }



        var approvedNames = target.RuntimeOptions.AllowedMcpToolNames

            .Concat(currentDraft.AllowedMcpToolNames)

            .ToHashSet(StringComparer.Ordinal);

        var crossModuleNames = proposed.AllowedMcpToolNames

            .Where(name => !approvedNames.Contains(name))

            .ToList();

        if (crossModuleNames.Count == 0)

        {

            return;

        }



        throw new BusinessException(AIHooshvareErrorCodes.InvalidCoachProposal)

            .WithData("UnavailableMcpTools", string.Join(",", crossModuleNames));

    }



    protected virtual Guid GetRequiredUserId()

    {

        return CurrentUser.Id ?? throw new AbpAuthorizationException();

    }



    private static HooshvarePlaygroundSessionDto MapSession(ChatSessionDto session)

    {

        return new HooshvarePlaygroundSessionDto

        {

            Id = session.Id,

            HooshvareId = session.AssistantId ?? Guid.Empty,

            Title = session.Title ?? string.Empty,

            CreationTime = session.CreationTime,

            LastModificationTime = session.LastModificationTime

        };

    }



    private static HooshvarePlaygroundMessageDto MapMessage(ChatMessageDto message)

    {

        return new HooshvarePlaygroundMessageDto

        {

            Id = message.Id,

            Role = MapRole(message.SenderKind),

            Content = message.Body,

            CreationTime = message.CreationTime

        };

    }



    private static HooshvareChatMessageDto MapHistoryMessage(ChatMessageDto message)

    {

        return new HooshvareChatMessageDto

        {

            Role = MapRole(message.SenderKind),

            Content = message.Body

        };

    }



    private static string MapRole(ChatMessageSenderKind senderKind)

    {

        return senderKind == ChatMessageSenderKind.Assistant

            ? SufiAIChatRoles.Assistant

            : senderKind == ChatMessageSenderKind.System

                ? SufiAIChatRoles.System

                : SufiAIChatRoles.User;

    }



    private static void AddDiff(

        ICollection<HooshvareConfigurationDiffDto> diffs,

        string field,

        string? current,

        string? proposed)

    {

        if (!string.Equals(current, proposed, StringComparison.Ordinal))

        {

            diffs.Add(new HooshvareConfigurationDiffDto

            {

                Field = field,

                CurrentValue = current,

                ProposedValue = proposed

            });

        }

    }



    private static T? DeserializeOrDefault<T>(string? json)

    {

        return json.IsNullOrWhiteSpace()

            ? default

            : JsonSerializer.Deserialize<T>(json, JsonOptions);

    }



    private async Task<List<Workspace>> LoadAvailableWorkspacesAsync()

    {

        await InheritedWorkspaceProjectionSynchronizer.EnsureCurrentTenantAsync();

        return await WorkspaceRepository.GetListAsync(maxResultCount: 1000);

    }



    private static HooshvarePlaygroundWorkspaceDto MapPlaygroundWorkspace(Workspace workspace)

    {

        return new HooshvarePlaygroundWorkspaceDto

        {

            Id = workspace.Id,

            Name = workspace.Name,

            Model = workspace.Model,

            IsActive = workspace.IsActive,

            IsInherited = workspace.IsInherited

        };

    }



    private static HooshvarePlaygroundPreviewResultDto RedactPreview(

        HooshvarePlaygroundPreviewResultDto result)

    {

        return new HooshvarePlaygroundPreviewResultDto

        {

            Message = result.Message,

            Model = result.Model,

            ModelConfigurationId = result.ModelConfigurationId,

            ModelDisplayName = result.ModelDisplayName,

            EffectiveConfigurationFingerprint = result.EffectiveConfigurationFingerprint,

            Diagnostics = new HooshvarePlaygroundDiagnosticsDto()

        };

    }



    protected class CoachProposalModel

    {

        public const int CurrentSchemaVersion = 1;



        public int SchemaVersion { get; set; }

        public HooshvareEditableConfigurationDto Configuration { get; set; } = new();

        public string Rationale { get; set; } = string.Empty;

    }

}

