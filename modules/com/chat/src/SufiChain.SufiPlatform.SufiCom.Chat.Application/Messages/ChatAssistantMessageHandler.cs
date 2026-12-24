using System;

using System.Collections.Generic;

using System.Diagnostics;

using System.Linq;

using System.Security.Claims;

using System.Text.Json;

using System.Threading.Tasks;

using System.Globalization;

using Microsoft.AspNetCore.Identity;

using Microsoft.Extensions.Logging;

using Microsoft.Extensions.Options;

using Microsoft.Extensions.Localization;

using SufiChain.SufiPlatform.EventBus;

using SufiChain.SufiPlatform.SufiCom.Chat.AiUsage;

using SufiChain.SufiPlatform.SufiCom.Chat.Configuration;

using SufiChain.SufiPlatform.SufiCom.Chat.Settings;

using SufiChain.SufiPlatform.SufiCom.Chat.Localization;

using SufiChain.SufiPlatform.SufiAI.Localization;

using SufiChain.SufiPlatform.SufiCom.Chat.ETOs;

using SufiChain.SufiPlatform.SufiCom.Chat.Messages;

using SufiChain.SufiPlatform.SufiCom.Chat.Realtime;

using SufiChain.SufiPlatform.SufiCom.Chat.Sessions;

using SufiChain.SufiPlatform.SufiCom.Chat.Usage;

using SufiChain.SufiPlatform.SufiCom.Chat.Mapping;

using SufiChain.SufiPlatform.SufiCom.Chat.Hooshvare;

using SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;

using SufiChain.SufiPlatform.SufiAI.Hooshvare.Agents;

using SufiChain.SufiPlatform.SufiAI.Hooshvare;

using SufiChain.SufiPlatform.SufiAI;

using SufiChain.SufiPlatform.FileManager;

using Volo.Abp;

using Volo.Abp.Timing;

using Volo.Abp.DependencyInjection;

using Volo.Abp.EventBus.Distributed;

using Volo.Abp.MultiTenancy;

using Volo.Abp.Security.Claims;

using Volo.Abp.Settings;

using Volo.Abp.Threading;

using Volo.Abp.Uow;

using Microsoft.Extensions.DependencyInjection;

using Microsoft.Extensions.Hosting;

using SufiIdentityUser = SufiChain.SufiPlatform.Identity.IdentityUser;

using SufiIdentityUserManager = SufiChain.SufiPlatform.Identity.IdentityUserManager;



namespace SufiChain.SufiPlatform.SufiCom.Chat.Application.Messages;



/// <summary>

/// Handles incoming user messages in AI Assistant conversations and generates AI responses.

/// </summary>

/// <remarks>

/// This handler runs in its own isolated UnitOfWork scopes instead of the caller's ambient

/// transaction. The user-message write that published <see cref="ChatMessageSentEto"/> must be

/// committed before this handler reads it back, so the read scope is a fresh, non-transactional

/// UoW that is completed before the (potentially slow) AI call. The assistant-message write then

/// happens in a separate fresh UoW. This prevents the AI HTTP call from being held open inside a

/// database transaction, which previously caused "An error occurred using a transaction" timeouts.

/// <para>

/// Inbox/outbox delivery has no HTTP principal. Attachment bytes are loaded in phase 1 before

/// the sender principal is restored, so <c>IFileStorageIntegrationService</c> must not require

/// <c>SufiFileManager.FileItems</c>. Before calling the hooshvare runtime (and MCP tools

/// that authorize through application services), this handler restores the sender user's claims

/// principal and tenant from the persisted message / event. Tenant and principal

/// <c>Change</c> must run synchronously in <see cref="HandleEventAsync"/> (not inside a nested

/// async helper) so AsyncLocal ambient values flow into the AI/MCP call.

/// </para>

/// </remarks>

[ExposeServices(typeof(IChatAssistantTurnProcessor), IncludeDefaults = true, IncludeSelf = true)]
public class ChatAssistantMessageHandler :

    IDistributedEventHandler<ChatMessageSentEto>,

    IChatAssistantTurnProcessor,

    ITransientDependency

{

    protected ILogger<ChatAssistantMessageHandler> Logger { get; }

    protected IOptions<ChatOptions> ChatOptions { get; }

    protected ChatAssistantTurnQueue TurnQueue { get; }

    protected IStringLocalizer<ChatResource> Localizer { get; }

    protected IStringLocalizer<AIResource>? AiLocalizer { get; }

    protected IClock Clock { get; }

    protected IChatSessionRepository SessionRepository { get; }

    protected IChatMessageRepository MessageRepository { get; }

    protected ChatMessageManager MessageManager { get; }

    protected IChatRealtimeNotifier RealtimeNotifier { get; }

    protected ChatApplicationMapper Mapper { get; }

    protected IHooshvareRuntimeAppService HooshvareRuntimeAppService { get; }

    protected IPlatformHooshvareResolver PlatformHooshvareResolver { get; }

    protected bool HooshvareRuntimeAvailable { get; }

    protected IUnitOfWorkManager UnitOfWorkManager { get; }

    protected IDistributedEventIdempotencyStore IdempotencyStore { get; }

    protected ICurrentTenant CurrentTenant { get; }

    protected ICurrentPrincipalAccessor CurrentPrincipalAccessor { get; }

    protected SufiIdentityUserManager UserManager { get; }

    protected IUserClaimsPrincipalFactory<SufiIdentityUser> UserClaimsPrincipalFactory { get; }

    protected IAbpClaimsPrincipalFactory AbpClaimsPrincipalFactory { get; }

    protected IHooshvareTurnProgressAccessor? ProgressAccessor { get; }

    protected IChatInboxAssistantAccessChecker AssistantAccessChecker { get; }

    protected ISufiAIMediaResolver? MediaResolver { get; }

    protected ISufiAIAudioService? AudioService { get; }

    protected HooshvareChatSessionTitleService? SessionTitleService { get; }

    protected ChatAssistantTurnUsageWriter UsageWriter { get; }



    /// <summary>

    /// 9.4 (sufi-chain#340): the assistant turn has no timer. Cancellation sources are the ambient

    /// caller token (HTTP abort / circuit close via ABP ICancellationTokenProvider) and host shutdown.

    /// </summary>
    protected ICancellationTokenProvider CancellationTokenProvider { get; }



    /// <summary>Resolved through the provider because a bare test host may not register a lifetime.</summary>
    protected IHostApplicationLifetime? ApplicationLifetime { get; }

    protected IChatAgentOrchestratorAppService? ChatAgentOrchestrator { get; }

    protected IStringLocalizer<AIHooshvareResource>? HooshvareLocalizer { get; }

    protected IHooshvareCatalogAppService? HooshvareCatalog { get; }

    protected IChatAgentTurnEntitlement? AgentTurnEntitlement { get; }

    protected ISettingProvider SettingProvider { get; }

    protected IChatAiEnablement AiEnablement { get; }

    protected bool HandlesAgentTurns { get; }



    public ChatAssistantMessageHandler(

        ILogger<ChatAssistantMessageHandler> logger,

        IStringLocalizer<ChatResource> localizer,

        IClock clock,

        IChatSessionRepository sessionRepository,

        IChatMessageRepository messageRepository,

        ChatMessageManager messageManager,

        IChatRealtimeNotifier realtimeNotifier,

        ChatApplicationMapper mapper,

        IHooshvareRuntimeAppService hooshvareRuntimeAppService,

        IPlatformHooshvareResolver platformHooshvareResolver,

        IUnitOfWorkManager unitOfWorkManager,

        IDistributedEventIdempotencyStore idempotencyStore,

        ICurrentTenant currentTenant,

        ICurrentPrincipalAccessor currentPrincipalAccessor,

        SufiIdentityUserManager userManager,

        IUserClaimsPrincipalFactory<SufiIdentityUser> userClaimsPrincipalFactory,

        IAbpClaimsPrincipalFactory abpClaimsPrincipalFactory,

        IHooshvareTurnProgressAccessor progressAccessor,

        IChatInboxAssistantAccessChecker assistantAccessChecker,

        ISufiAIMediaResolver mediaResolver,

        ISufiAIAudioService audioService,

        HooshvareChatSessionTitleService sessionTitleService,

        IOptions<ChatOptions> chatOptions,

        ChatAssistantTurnQueue turnQueue,

        ChatAssistantTurnUsageWriter usageWriter,

        IServiceProvider serviceProvider)

    {

        Logger = logger;

        Localizer = localizer;

        Clock = clock;

        SessionRepository = sessionRepository;

        MessageRepository = messageRepository;

        MessageManager = messageManager;

        RealtimeNotifier = realtimeNotifier;

        Mapper = mapper;

        HooshvareRuntimeAppService = hooshvareRuntimeAppService;

        PlatformHooshvareResolver = platformHooshvareResolver;

        UnitOfWorkManager = unitOfWorkManager;

        IdempotencyStore = idempotencyStore;

        CurrentTenant = currentTenant;

        CurrentPrincipalAccessor = currentPrincipalAccessor;

        UserManager = userManager;

        UserClaimsPrincipalFactory = userClaimsPrincipalFactory;

        AbpClaimsPrincipalFactory = abpClaimsPrincipalFactory;

        ProgressAccessor = progressAccessor;

        AssistantAccessChecker = assistantAccessChecker;

        MediaResolver = mediaResolver;

        AudioService = audioService;

        SessionTitleService = sessionTitleService;

        ChatOptions = chatOptions;

        TurnQueue = turnQueue;

        UsageWriter = usageWriter;

        HooshvareRuntimeAvailable = true;

        CancellationTokenProvider = serviceProvider.GetService<ICancellationTokenProvider>()

            ?? NullCancellationTokenProvider.Instance;

        ApplicationLifetime = serviceProvider.GetService<IHostApplicationLifetime>();

        SettingProvider = serviceProvider.GetRequiredService<ISettingProvider>();

        AiEnablement = serviceProvider.GetRequiredService<IChatAiEnablement>();

        HandlesAgentTurns = ChatAgentTurnHost.HandlesTurns(serviceProvider);

        ChatAgentOrchestrator = serviceProvider.GetService<IChatAgentOrchestratorAppService>();

        HooshvareLocalizer = serviceProvider.GetRequiredService<IStringLocalizer<AIHooshvareResource>>();

        HooshvareCatalog = serviceProvider.GetRequiredService<IHooshvareCatalogAppService>();

        AgentTurnEntitlement = serviceProvider.GetRequiredService<IChatAgentTurnEntitlement>();

        AiLocalizer = serviceProvider.GetService<IStringLocalizer<AIResource>>();

    }



    public ChatAssistantMessageHandler(IServiceProvider serviceProvider)

    {

        Logger = serviceProvider.GetRequiredService<ILogger<ChatAssistantMessageHandler>>();

        Localizer = serviceProvider.GetRequiredService<IStringLocalizer<ChatResource>>();

        Clock = serviceProvider.GetRequiredService<IClock>();

        SessionRepository = serviceProvider.GetRequiredService<IChatSessionRepository>();

        MessageRepository = serviceProvider.GetRequiredService<IChatMessageRepository>();

        MessageManager = serviceProvider.GetRequiredService<ChatMessageManager>();

        RealtimeNotifier = serviceProvider.GetRequiredService<IChatRealtimeNotifier>();

        Mapper = serviceProvider.GetRequiredService<ChatApplicationMapper>();

        UnitOfWorkManager = serviceProvider.GetRequiredService<IUnitOfWorkManager>();

        IdempotencyStore = serviceProvider.GetRequiredService<IDistributedEventIdempotencyStore>();

        CurrentTenant = serviceProvider.GetRequiredService<ICurrentTenant>();

        CurrentPrincipalAccessor = serviceProvider.GetRequiredService<ICurrentPrincipalAccessor>();

        UserManager = serviceProvider.GetRequiredService<SufiIdentityUserManager>();

        UserClaimsPrincipalFactory = serviceProvider.GetRequiredService<IUserClaimsPrincipalFactory<SufiIdentityUser>>();

        AbpClaimsPrincipalFactory = serviceProvider.GetRequiredService<IAbpClaimsPrincipalFactory>();

        AssistantAccessChecker = serviceProvider.GetRequiredService<IChatInboxAssistantAccessChecker>();

        ChatOptions = serviceProvider.GetRequiredService<IOptions<ChatOptions>>();

        TurnQueue = serviceProvider.GetRequiredService<ChatAssistantTurnQueue>();

        UsageWriter = serviceProvider.GetRequiredService<ChatAssistantTurnUsageWriter>();

        HooshvareRuntimeAppService = serviceProvider.GetService<IHooshvareRuntimeAppService>()!;

        PlatformHooshvareResolver = serviceProvider.GetService<IPlatformHooshvareResolver>()!;

        ProgressAccessor = serviceProvider.GetService<IHooshvareTurnProgressAccessor>()!;

        MediaResolver = serviceProvider.GetService<ISufiAIMediaResolver>()!;

        AudioService = serviceProvider.GetService<ISufiAIAudioService>()!;

        SessionTitleService = serviceProvider.GetService<HooshvareChatSessionTitleService>()!;

        HooshvareRuntimeAvailable = HooshvareRuntimeAppService != null && PlatformHooshvareResolver != null;

        CancellationTokenProvider = serviceProvider.GetService<ICancellationTokenProvider>()

            ?? NullCancellationTokenProvider.Instance;

        ApplicationLifetime = serviceProvider.GetService<IHostApplicationLifetime>();

        SettingProvider = serviceProvider.GetRequiredService<ISettingProvider>();

        AiEnablement = serviceProvider.GetRequiredService<IChatAiEnablement>();

        HandlesAgentTurns = ChatAgentTurnHost.HandlesTurns(serviceProvider);

        ChatAgentOrchestrator = serviceProvider.GetService<IChatAgentOrchestratorAppService>();

        HooshvareLocalizer = serviceProvider.GetService<IStringLocalizer<AIHooshvareResource>>()!;

        HooshvareCatalog = serviceProvider.GetService<IHooshvareCatalogAppService>()!;

        AgentTurnEntitlement = serviceProvider.GetService<IChatAgentTurnEntitlement>()!;

        AiLocalizer = serviceProvider.GetService<IStringLocalizer<AIResource>>();

    }



    public Task HandleEventAsync(ChatMessageSentEto eventData)

    {

        Logger.LogDebug("Chat assistant message event received. MessageId={MessageId}, SessionId={SessionId}, SenderKind={SenderKind}",

            eventData.MessageId, eventData.SessionId, eventData.SenderKind);



        if (!HandlesAgentTurns || !HooshvareRuntimeAvailable)

        {

            Logger.LogDebug(

                "This host does not handle chat-agent turns. MessageId={MessageId}",

                eventData.MessageId);

            return Task.CompletedTask;

        }



        // Only process user/visitor messages, not assistant messages

        if (eventData.SenderKind == ChatMessageSenderKind.Assistant ||

            eventData.SenderKind == ChatMessageSenderKind.System)

        {

            Logger.LogDebug("Skipping chat assistant processing because message is from assistant or system");

            return Task.CompletedTask;

        }



        TurnQueue.Enqueue(eventData);

        return Task.CompletedTask;

    }



    public async Task ProcessAsync(ChatMessageSentEto eventData)

    {

        if (!HooshvareRuntimeAvailable)

        {

            Logger.LogDebug("Skipping chat assistant processing because Hooshvare runtime is unavailable.");

            return;

        }

        try

        {

            // Phase 1: read everything needed for the AI call inside a fresh, non-transactional

            // UoW, then complete it so no database transaction stays open during the AI HTTP call.

            // Inbox already restores tenant from the ETO; Change here keeps media resolution

            // on the same tenant when the handler runs without inbox.

            ChatAssistantContext? context;

            using (CurrentTenant.Change(eventData.TenantId))

            {

                context = await LoadAssistantContextAsync(eventData);

            }



            if (context == null)

            {

                await NotifyIfAssistantAiDisabledAsync(eventData);

                return;

            }



            // sufi-chain#571: read the feature and Chat.Ai.Enabled again after context load.

            // A turn queued while AI was on must not call the model if it was turned off

            // before this execution. Skip before the idempotency claim and any usage row.

            using (CurrentTenant.Change(context.TenantId))

            {

                if (!await AiEnablement.IsInvocationAllowedAsync())

                {

                    Logger.LogInformation(

                        "Skipping chat assistant reply because Chat AI is disabled. SessionId={SessionId}",

                        eventData.SessionId);

                    await BroadcastAssistantErrorAsync(eventData.SessionId, eventData.TenantId, isAvailability: true);

                    return;

                }

            }



            // Claim only after this handler knows it owns the turn. Shared event ids must not

            // starve LiveChat (or other ChatMessageSentEto consumers).

            if (eventData.Id != Guid.Empty &&

                !await IdempotencyStore.TryBeginAsync(

                    eventData.Id,

                    eventData.TenantId,

                    handlerKey: nameof(ChatAssistantMessageHandler)))

            {

                Logger.LogDebug(

                    "Skipping duplicate chat assistant event. EventId={EventId}, MessageId={MessageId}",

                    eventData.Id,

                    eventData.MessageId);

                return;

            }



            // Phase 2: restore sender security context, then call AI outside any ambient UoW.

            // Tenant/principal Change MUST be applied in this method (not a nested async helper)

            // so AsyncLocal values flow into SendAsync / MCP tool authorization.

            Logger.LogDebug("Calling AI service for chat assistant. HistoryCount={HistoryCount}, Workspace={Workspace}",

                context.ConversationHistory.Count, context.WorkspaceName);



            using (CurrentTenant.Change(context.TenantId))

            {

                ClaimsPrincipal? principal = null;

                if (context.SenderUserId.HasValue)

                {

                    principal = await CreateSenderPrincipalAsync(context.SenderUserId.Value);

                    if (principal == null)

                    {

                        Logger.LogWarning(

                            "Chat assistant sender principal could not be created. SessionId={SessionId}, SenderUserId={SenderUserId}",

                            eventData.SessionId,

                            context.SenderUserId);

                        await BroadcastAssistantErrorAsync(eventData.SessionId, eventData.TenantId, isAvailability: true);

                        return;

                    }

                }

                else

                {

                    Logger.LogWarning(

                        "Chat assistant event has no verified sender; the turn runs anonymous (sufi-chain#384). SessionId={SessionId}",

                        eventData.SessionId);

                }



                // Always set the principal explicitly: the sender, or an empty (anonymous) one, never the ambient.

                using (CurrentPrincipalAccessor.Change(principal ?? new ClaimsPrincipal(new ClaimsIdentity())))

                using (ProgressAccessor?.Begin(eventData.SessionId, context.TenantId))

                {

                    Logger.LogInformation(

                        "Chat assistant security context active. SessionId={SessionId}, SenderUserId={SenderUserId}, TenantId={TenantId}, IsAuthenticated={IsAuthenticated}",

                        eventData.SessionId,

                        context.SenderUserId,

                        context.TenantId,

                        principal?.Identity?.IsAuthenticated == true);



                    if (context.RequiresInboxAssistantAccess)

                    {

                        await AssistantAccessChecker.EnsureCanAccessAsync(context.HooshvareId);

                    }



                    // A positive AssistantTurnTimeoutSeconds wins over Chat.Ai.TurnTimeoutSeconds.
                    // Zero arms no total cap (sufi-chain#551). The same token is what the hooshvare
                    // runtime, stream, and provider retries observe.
                    var deadlineSeconds = ChatAssistantTurnBudget.Resolve(
                        ChatOptions.Value.AssistantTurnTimeoutSeconds,
                        await SettingProvider.GetOrNullAsync(ChatSettingNames.Ai.TurnTimeoutSeconds));
                    using var turnTimeout = ChatAssistantTurnCancellation.Create(

                        ApplicationLifetime?.ApplicationStopping ?? CancellationToken.None,

                        CancellationTokenProvider.Token,

                        deadlineSeconds);

                    var turnClock = Stopwatch.StartNew();

                    var homeAgentId = PlatformHooshvareResolver is null

                        ? Guid.Empty

                        : await PlatformHooshvareResolver.TryGetRuntimeIdByKeyAsync(

                        ChatHooshvareKeys.HomeAgent.Key,

                        turnTimeout.Token);

                    if (ChatAgentOrchestrator != null

                        && homeAgentId != Guid.Empty

                        && homeAgentId == context.HooshvareId)

                    {

                        context.UserMessageContext.TryGetValue("pageId", out var pageId);

                        var agentTurn = await ChatAgentOrchestrator.HandleUserMessageAsync(new ChatAgentUserTurnInput

                        {

                            SessionId = context.SessionId,

                            UserMessageId = eventData.MessageId,

                            Text = context.UserMessageBody,

                            PageId = pageId,

                            Culture = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName

                        }, turnTimeout.Token);

                        if (agentTurn.QuestionPosted)

                        {

                            return;

                        }



                        if (!string.IsNullOrWhiteSpace(agentTurn.AssistantBody))

                        {

                            await PersistAndBroadcastAssistantResponseAsync(

                                eventData.SessionId,

                                ChatAssistantReplyIdentity.OperationId(eventData.MessageId, eventData.Id),

                                agentTurn.AssistantBody,

                                context.UserMessageBody);

                            return;

                        }

                        throw new BusinessException(ChatErrorCodes.AiUnavailable);

                    }

                    var agentKind = await IsAgentKindAsync(context.HooshvareId);

                    if (agentKind)

                    {

                        if (AgentTurnEntitlement != null)

                        {

                            await AgentTurnEntitlement.EnsureAgentInPlanAsync(turnTimeout.Token);

                            await AgentTurnEntitlement.EnsureQuotaAsync(context.SessionId, turnTimeout.Token);

                        }

                    }

                    HooshvareRuntimeResultDto aiResponse;

                    try

                    {

                        using var suppressInnerRecording = agentKind ? ChatAgentTurnRecording.SuppressInner() : null;

                        aiResponse = await HooshvareRuntimeAppService.SendAsync(new HooshvareRuntimeRequestDto

                        {

                            HooshvareId = context.HooshvareId,

                            Message = context.UserMessageBody,

                            MessageContentParts = context.MessageContentParts,

                            ConversationHistory = context.ConversationHistory,

                            SessionId = context.SessionId,

                            PersistChatSession = false,

                            ModelConfigurationId = context.ModelConfigurationId,
                            ReasoningEffort = context.ReasoningEffort,

                            MetadataJson = HooshvareRequestContextMetadata.BuildJson(

                                BuildAssistantRequestContext(context))

                        }, turnTimeout.Token);

                    }

                    catch (Exception exception) when (turnTimeout.IsCancellationRequested)

                    {

                        turnClock.Stop();

                        // A turn the user (stop / request abort / circuit close) or the shutdown cancelled

                        // is not a failure. An opted-in deadline broadcasts the localized timeout notice.

                        if (exception is OperationCanceledException &&

                            (ApplicationLifetime?.ApplicationStopping.IsCancellationRequested == true ||

                             CancellationTokenProvider.Token.IsCancellationRequested))

                        {

                            Logger.LogInformation(

                                "Chat assistant turn was cancelled. SessionId={SessionId}, MessageId={MessageId}, ElapsedMs={ElapsedMs}",

                                eventData.SessionId,

                                eventData.MessageId,

                                turnClock.ElapsedMilliseconds);

                            return;

                        }

                        Logger.LogWarning(

                            "Chat assistant turn hit the opted-in deadline. SessionId={SessionId}, MessageId={MessageId}, ElapsedMs={ElapsedMs}, DeadlineSeconds={DeadlineSeconds}",

                            eventData.SessionId,

                            eventData.MessageId,

                            turnClock.ElapsedMilliseconds,

                            deadlineSeconds);

                        await BroadcastAssistantErrorAsync(eventData.SessionId, eventData.TenantId, isTimeout: true);

                        return;

                    }



                    Logger.LogInformation(

                        "Chat assistant AI response received. SessionId={SessionId}, HooshvareId={HooshvareId}, RagWorkspaceName={RagWorkspaceName}, RagProjectId={RagProjectId}, MessageLength={MessageLength}, TotalTokens={TotalTokens}, UsedRag={UsedRag}, RetrievedChunkCount={RetrievedChunkCount}, UsedMcp={UsedMcp}",

                        context.SessionId,

                        context.HooshvareId,

                        aiResponse.ResolvedRagWorkspaceName,

                        aiResponse.ResolvedRagProjectId,

                        aiResponse.Message?.Length ?? 0,

                        aiResponse.TotalTokens,

                        aiResponse.UsedRag,

                        aiResponse.RetrievedChunkCount,

                        aiResponse.UsedMcp);



                    if (!string.IsNullOrWhiteSpace(aiResponse.ResolvedRagWorkspaceName)

                        && aiResponse.RetrievedChunkCount == 0)

                    {

                        Logger.LogWarning(

                            "Chat assistant turn completed without retrieved KB chunks. SessionId={SessionId}, HooshvareId={HooshvareId}, RagWorkspaceName={RagWorkspaceName}, RagProjectId={RagProjectId}, RetrievedChunkCount={RetrievedChunkCount}",

                            context.SessionId,

                            context.HooshvareId,

                            aiResponse.ResolvedRagWorkspaceName,

                            aiResponse.ResolvedRagProjectId,

                            aiResponse.RetrievedChunkCount);

                    }



                    // 9.4 (sufi-chain#340): a session closed while the model was working must not

                    // receive the late reply, and that drop is not an assistant failure.

                    var liveSession = await SessionRepository.FindAsync(context.SessionId, false, turnTimeout.Token);

                    if (liveSession == null || liveSession.Status == ChatSessionStatus.Closed)

                    {

                        Logger.LogInformation(

                            "Chat assistant reply dropped because the session is closed. SessionId={SessionId}, MessageId={MessageId}",

                            eventData.SessionId,

                            eventData.MessageId);

                        return;

                    }



                    if (agentKind && AgentTurnEntitlement != null)

                    {

                        await AgentTurnEntitlement.RecordCompletedTurnAsync(

                            context.SessionId,

                            aiResponse.InputTokens,

                            aiResponse.OutputTokens,

                            aiResponse.TotalTokens,

                            aiResponse.Model,

                            aiResponse.WorkspaceName,

                            turnTimeout.Token);

                    }

                    else

                    {

                        await UsageWriter.TryRecordAutoReplyAsync(

                            context.SessionId,

                            aiResponse.InputTokens,

                            aiResponse.OutputTokens,

                            aiResponse.TotalTokens,

                            aiResponse.Model,

                            aiResponse.WorkspaceName);

                    }



                    // Phase 3: persist the assistant message + broadcast inside a separate fresh UoW.

                    await PersistAndBroadcastAssistantResponseAsync(

                        eventData.SessionId,

                        ChatAssistantReplyIdentity.OperationId(eventData.MessageId, eventData.Id),

                        aiResponse.Message ?? string.Empty,

                        context.UserMessageBody,

                        aiResponse.WebResearch);

                }

            }

        }

        catch (Exception ex)

        {

            Logger.LogError(ex, "Error processing AI assistant message. SessionId={SessionId}, MessageId={MessageId}",

                eventData.SessionId, eventData.MessageId);

            // Broadcast a localized notice as an assistant message so the UI clears its "thinking"

            // indicator and the user sees a proper message in the timeline instead of an indefinite

            // hang. When the hooshvare or workspace is not configured/active we show a graceful

            // "AI unavailable" hint rather than a hard error; for transient failures we show a

            // "couldn't generate a reply" notice. Never let the notice break the event bus.

            var planNotice = AgentTurnNotice(ex);

            var isTimeout = IsChatReplyTimeout(ex);

            var isAccessDenied = !isTimeout && IsAccessDeniedException(ex);

            var isAvailability = !isTimeout && (isAccessDenied || IsAvailabilityException(ex));

            await BroadcastAssistantErrorAsync(

                eventData.SessionId,

                eventData.TenantId,

                isAvailability,

                isAccessDenied,

                isTimeout,

                planNotice,

                ex);

        }

    }



    /// <summary>

    /// Builds a claims principal for the sender. Does not call

    /// <see cref="ICurrentPrincipalAccessor.Change"/> for the final ambient scope — that must

    /// happen synchronously in <see cref="HandleEventAsync"/> so AsyncLocal auth flows to MCP tools.

    /// </summary>

    /// <summary>

    /// The user a chat assistant turn runs for (sufi-chain#384): the event sender, else the stored

    /// message sender. Null means anonymous. The session creator is never used as a fallback.

    /// </summary>

    public static Guid? ResolveTurnSenderUserId(Guid? eventSenderUserId, Guid? messageSenderUserId)

        => eventSenderUserId ?? messageSenderUserId;



    protected virtual async Task<ClaimsPrincipal?> CreateSenderPrincipalAsync(Guid senderUserId)

    {

        try

        {

            var user = await UserManager.FindByIdAsync(senderUserId.ToString());

            if (user == null)

            {

                return null;

            }



            var principal = await UserClaimsPrincipalFactory.CreateAsync(user);

            // Enrich with ABP contributors (tenant/edition/dynamic claims) while temporarily

            // ambient for contributors that read ICurrentPrincipalAccessor during create.

            using (CurrentPrincipalAccessor.Change(principal))

            {

                await AbpClaimsPrincipalFactory.CreateAsync(principal);

            }



            return principal;

        }

        catch (Exception ex)

        {

            Logger.LogWarning(ex, "Failed to create chat assistant sender principal. SenderUserId={SenderUserId}", senderUserId);

            return null;

        }

    }



    protected virtual bool IsChatReplyTimeout(Exception ex)
    {
        for (var current = ex; current != null; current = current.InnerException)
        {
            if (current is Volo.Abp.BusinessException business &&
                business.Code == AIErrorCodes.ChatReplyTimedOut)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>

    /// Returns <c>true</c> when the exception indicates the hooshvare or AI workspace is not

    /// configured, disabled, or unhealthy (an availability/config problem rather than a transient

    /// runtime failure). These cases must surface to the user as a friendly hint, not an error.

    /// </summary>

    protected virtual bool IsAvailabilityException(Exception ex)

    {

        if (ex is not BusinessException businessException)

        {

            return false;

        }



        return businessException.Code == AIHooshvareErrorCodes.HooshvareNotFound

               || businessException.Code == AIHooshvareErrorCodes.HooshvareDisabled

               || businessException.Code == AIHooshvareErrorCodes.WorkspaceRequired

               || businessException.Code == AIHooshvareErrorCodes.McpRequiresChatCompletions

               || businessException.Code == AIHooshvareErrorCodes.McpProviderNotSupported

               || businessException.Code == AIHooshvareErrorCodes.McpWorkspaceNotReady

               || string.Equals(businessException.Code, "AIHooshvare:ChatUnavailable", StringComparison.Ordinal);

    }



    protected virtual async Task<bool> IsAgentKindAsync(Guid hooshvareId)

    {

        try

        {

            if (HooshvareCatalog is null)

            {

                return false;

            }

            var bound = await HooshvareCatalog.GetAsync(hooshvareId);

            return bound.Kind == HooshvareKind.Agent;

        }

        catch (Volo.Abp.BusinessException exception) when (exception.Code == AIHooshvareErrorCodes.HooshvareNotFound)

        {

            return false;

        }

    }



    protected virtual string? AgentTurnNotice(Exception ex)

    {

        if (ex is not Volo.Abp.BusinessException businessException || string.IsNullOrWhiteSpace(businessException.Code))

        {

            return null;

        }



        if (businessException.Code == AIHooshvareErrorCodes.AgentNotInPlan)

        {

            return HooshvareLocalizer?[businessException.Code].Value ?? businessException.Code;

        }



        if (businessException.Code == ChatErrorCodes.AiTokenLimitExceeded)

        {

            return Localizer[businessException.Code].Value;

        }



        if (businessException.Code == ChatErrorCodes.AgentNeedsToolCallingModel)

        {

            return Localizer[businessException.Code].Value;

        }



        return null;

    }



    protected virtual bool IsAccessDeniedException(Exception ex)

    {

        return ex is BusinessException businessException

               && businessException.Code == ChatErrorCodes.InboxAssistantAccessDenied;

    }



    /// <summary>

    /// Loads the session, the incoming user message, and conversation history inside a fresh,

    /// non-transactional UnitOfWork that is completed before returning. Returns <c>null</c> when the

    /// session should not trigger an assistant reply.

    /// </summary>

    private async Task NotifyIfAssistantAiDisabledAsync(ChatMessageSentEto eventData)

    {

        using (CurrentTenant.Change(eventData.TenantId))

        using (var uow = UnitOfWorkManager.Begin(requiresNew: true, isTransactional: false))

        {

            var session = await SessionRepository.GetAsync(eventData.SessionId);

            if (session.ConversationKind != ConversationKind.Assistant ||

                session.Status == ChatSessionStatus.Closed ||

                session.IsExternallyOrchestrated())

            {

                return;

            }



            if (!await AiEnablement.IsInvocationAllowedAsync())

            {

                await BroadcastAssistantErrorAsync(eventData.SessionId, eventData.TenantId, isAvailability: true);

            }



            await uow.CompleteAsync();

        }

    }



    protected virtual async Task<ChatAssistantContext?> LoadAssistantContextAsync(ChatMessageSentEto eventData)

    {

        using var uow = UnitOfWorkManager.Begin(requiresNew: true, isTransactional: false);



        var session = await SessionRepository.GetAsync(eventData.SessionId);



        Logger.LogDebug("Chat assistant session loaded. ConversationKind={Kind}, Status={Status}",

            session.ConversationKind, session.Status);



        // Only process Assistant conversations

        if (session.ConversationKind != ConversationKind.Assistant)

        {

            Logger.LogDebug("Skipping chat assistant processing because conversation is not assistant");

            return null;

        }



        if (session.Status == ChatSessionStatus.Closed)

        {

            Logger.LogDebug("Skipping chat assistant processing because session is closed");

            return null;

        }



        if (session.IsExternallyOrchestrated())

        {

            Logger.LogDebug("Skipping chat assistant processing because session is externally orchestrated");

            return null;

        }



        // The incoming message must already be committed; read it back from a fresh scope.

        var userMessage = await MessageRepository.GetAsync(eventData.MessageId);



        Logger.LogDebug("Chat assistant user message loaded. BodyLength={Length}",

            userMessage.Body?.Length ?? 0);



        var hooshvareId = session.GetAssistantId()

                        ?? (PlatformHooshvareResolver is null

                            ? Guid.Empty

                            : await PlatformHooshvareResolver.GetRuntimeIdByKeyAsync(ChatHooshvareKeys.PublicAssistant.Key));

        var workspaceName = session.GetAssistantWorkspaceName();



        // Get conversation history (last 20 messages)

        var historyMessages = await MessageRepository.GetListBySessionAsync(

            session.Id,

            includeInternal: false,

            skipCount: 0,

            maxResultCount: 20);



        var conversationHistory = historyMessages

            .Where(m => m.Id != eventData.MessageId) // Exclude current message

            .OrderBy(m => m.CreationTime)

            .Select(m => new HooshvareChatMessageDto

            {

                Role = m.SenderKind == ChatMessageSenderKind.Assistant ? "assistant" : "user",

                Content = m.Body ?? string.Empty

            })

            .ToList();



            // sufi-chain#571: stop before media resolution and speech-to-text. Those calls

            // reach a provider. The same gate is read again before the assistant model call.

            if (!await AiEnablement.IsInvocationAllowedAsync())

            {

                Logger.LogInformation(

                    "Skipping chat assistant reply because Chat AI is disabled. SessionId={SessionId}",

                    eventData.SessionId);

                return null;

            }



            var media = MediaResolver is null

                ? []

                : await MediaResolver.ResolveAsync(

                userMessage.AttachmentFileIds,

                new SufiAIMediaResolutionContext

                {

                    TenantId = userMessage.TenantId ?? eventData.TenantId ?? session.TenantId,

                    SessionId = session.Id,

                    AllowOperatorGallery = false

                });

        var audio = media.Where(x => x.Kind == SufiAIMediaKind.Audio).ToList();

        var text = userMessage.Body ?? string.Empty;

        foreach (var item in audio)

        {

            if (AudioService is null)

            {

                break;

            }

            var transcript = await AudioService.TranscribeAsync(new SufiAITranscriptionRequest

            {

                WorkspaceName = session.GetAssistantWorkspaceName() ?? string.Empty,

                AudioData = item.Bytes,

                AudioFormat = ResolveAudioFormat(item.MimeType)

            });

            if (string.IsNullOrWhiteSpace(transcript.Text))

                throw new BusinessException(SufiAIMediaErrorCodes.TranscriptionFailed);

            text = string.IsNullOrWhiteSpace(text) ? transcript.Text : text + "\n" + transcript.Text;

        }

        var imageParts = media.Where(x => x.Kind == SufiAIMediaKind.Image)

            .Select(x => new HooshvareChatContentPartDto

            {

                Type = "image",

                MimeType = x.MimeType,

                DataUrl = $"data:{x.MimeType};base64,{Convert.ToBase64String(x.Bytes)}"

            }).ToList();

        var fileParts = media.Where(x => x.Kind == SufiAIMediaKind.Pdf)
            .Select(x => new HooshvareChatContentPartDto
            {
                Type = "file",
                MimeType = x.MimeType,
                FileName = x.FileName,
                DataUrl = $"data:{x.MimeType};base64,{Convert.ToBase64String(x.Bytes)}"
            }).ToList();

        imageParts.AddRange(fileParts);

        // sufi-chain#384: only a verified sender binds the turn. A message without a sender is an

        // anonymous turn; it never borrows the session creator's identity.

        var senderUserId = ResolveTurnSenderUserId(eventData.SenderUserId, userMessage.SenderUserId);

        var tenantId = eventData.TenantId ?? userMessage.TenantId ?? session.TenantId;



        await uow.CompleteAsync();



        return new ChatAssistantContext(

            session.Id,

            text,

            hooshvareId,

            workspaceName,

            conversationHistory,

            session.ChannelOrigin.ToString(),

            HooshvareRequestContextMetadata.TryParseContext(

                JsonSerializer.Serialize(userMessage.ExtraProperties)),

            senderUserId,

            tenantId,

            AssistantAccessChecker.AppliesTo(session),

            imageParts,

            eventData.ModelConfigurationId,

            eventData.ReasoningEffort);

    }



    /// <summary>

    /// Converts a MIME type (for example, <c>audio/webm;codecs=opus</c>) to the

    /// provider format token expected by the transcription service.

    /// </summary>

    protected virtual string ResolveAudioFormat(string? mimeType)

    {

        if (string.IsNullOrWhiteSpace(mimeType))

        {

            return "webm";

        }



        var format = mimeType.Trim();

        var slash = format.IndexOf('/');

        if (slash >= 0 && slash < format.Length - 1)

        {

            format = format[(slash + 1)..];

        }



        var separator = format.IndexOf(';');

        if (separator >= 0)

        {

            format = format[..separator];

        }



        return string.IsNullOrWhiteSpace(format)

            ? "webm"

            : format.Trim();

    }



    /// <summary>

    /// Stores the assistant reply in one transaction, then broadcasts each part.

    /// A later part failure rolls back the earlier parts, so nothing is broadcast for a failed write.

    /// </summary>

    protected virtual async Task PersistAndBroadcastAssistantResponseAsync(

        Guid sessionId,

        Guid operationId,

        string assistantBody,

        string userMessageBody,

        HooshvareWebResearchDto? webResearch = null)

    {

        // sufi-chain#551: the body column is 16000 characters. A longer reply is several messages, in order.

        var webSources = webResearch?.Used == true

            ? new Volo.Abp.Data.ExtraPropertyDictionary { ["webSources"] = webResearch.Sources.Select(source => new { source.Title, source.Url }).ToArray() }

            : null;

        // Text-only tool-call markup (or an empty model body) must still clear Waiting.
        // Persist a short notice when the transcript would otherwise write nothing.
        if (string.IsNullOrWhiteSpace(assistantBody))
        {
            await BroadcastAssistantErrorAsync(sessionId, CurrentTenant.Id);
            return;
        }

        var saved = await MessageManager.SaveAssistantTranscriptAsync(sessionId, assistantBody, operationId == Guid.Empty ? Guid.NewGuid() : operationId, webSources, isAuthorizedOperator: true);
        if (saved.AlreadyStored)
        {
            Logger.LogInformation(
                "Chat assistant reply already stored for this user message. SessionId={SessionId} OperationId={OperationId}",
                sessionId,
                operationId);
            return;
        }

        var created = saved.Messages;

        if (created.Count == 0)

        {

            await BroadcastAssistantErrorAsync(sessionId, CurrentTenant.Id);

            return;

        }



        using var uow = UnitOfWorkManager.Begin(requiresNew: true, isTransactional: false);

        var session = await SessionRepository.GetAsync(sessionId);

        var provisionalTitle = session.Title;

        var principalUserId = CurrentPrincipalAccessor.Principal?.FindFirst(AbpClaimTypes.UserId)?.Value;

        var ownedSession = session.CreatorId.HasValue &&

                           Guid.TryParse(principalUserId, out var userId) &&

                           userId == session.CreatorId;

        try

        {

            if (SessionTitleService is null)

            {

                return;

            }

            await SessionTitleService.TrySetFromFirstExchangeAsync(

                sessionId,

                userMessageBody,

                assistantBody,

                ownedSession,

                treatTitleAsProvisionalWhenEquals: provisionalTitle,

                shortTitle: true);

        }

        catch (Exception ex)

        {

            Logger.LogDebug(ex, "Chat assistant session title was not updated. SessionId={SessionId}", sessionId);

        }



        await uow.CompleteAsync();



        try

        {

            foreach (var assistantMessage in created)

            {

                await RealtimeNotifier.NotifyMessageSentAsync(Mapper.ToDto(assistantMessage));

                Logger.LogDebug("Chat assistant response broadcast via SignalR. MessageId={MessageId}", assistantMessage.Id);

            }

        }

        catch (Exception ex)

        {

            Logger.LogWarning(ex, "Chat assistant transcript was stored but the broadcast failed. SessionId={SessionId}", sessionId);

        }

    }



    protected virtual string LocalizeTurnFailure(string messageKey)

    {

        if (messageKey.StartsWith("AI:", StringComparison.Ordinal) && AiLocalizer != null)

        {

            var provider = AiLocalizer[messageKey];

            if (!provider.ResourceNotFound && !string.IsNullOrWhiteSpace(provider.Value))

            {

                return provider.Value;

            }

        }



        var chat = Localizer[messageKey];

        if (!chat.ResourceNotFound && !string.IsNullOrWhiteSpace(chat.Value))

        {

            return chat.Value;

        }



        var fallback = Localizer["Chat:AiReplyFailed"];

        return string.IsNullOrWhiteSpace(fallback.Value) ? messageKey : fallback.Value;

    }



    /// <summary>

    /// Broadcasts a localized assistant error notice to the session's SignalR group so the chat

    /// timeline shows a proper error message and clears its "thinking" state. This is an ephemeral

    /// notice (not persisted) to avoid re-throwing if the underlying session/provider is the cause

    /// of the failure. The client renders <see cref="ChatMessageDto.Body"/> directly.

    /// </summary>

    protected virtual async Task BroadcastAssistantErrorAsync(

        Guid sessionId,

        Guid? tenantId,

        bool isAvailability = false,

        bool isAccessDenied = false,

        bool isTimeout = false,

        string? body = null,

        Exception? failure = null)

    {

        try

        {

            // Availability/config problems (hooshvare disabled, workspace missing) show a friendly

            // "AI unavailable" hint; everything else is a transient "couldn't reply" error.

            // Plan/quota notices keep their prepared body. Timeouts keep the dedicated key.

            // Provider failures use the AI resource key so the bubble is never blank.

            string errorMessage;

            string messageKey;

            if (!string.IsNullOrWhiteSpace(body))

            {

                messageKey = "Chat:AiReplyFailed";

                errorMessage = body;

            }

            else if (isTimeout)

            {

                messageKey = "Chat:AiReplyTimedOut";

                errorMessage = LocalizeTurnFailure(messageKey);

            }

            else

            {

                messageKey = ChatTurnFailureText.LocalizationKey(failure, isAvailability, isAccessDenied);

                errorMessage = LocalizeTurnFailure(messageKey);

            }



            var errorDto = new ChatMessageDto

            {

                Id = Guid.NewGuid(),

                TenantId = tenantId,

                SessionId = sessionId,

                Body = errorMessage,

                // Always Assistant so the UI clears its "thinking" spinner (it only clears on

                // Assistant messages). The message text conveys availability vs transient failure.

                SenderKind = ChatMessageSenderKind.Assistant,

                SenderUserId = null,

                AnonymousVisitorId = null,

                IsInternal = false,

                CreationTime = Clock.Now,

                CreatorId = null

            };

            errorDto.ExtraProperties[ChatMessageExtraPropertyKeys.EphemeralNotice] = true;



            await RealtimeNotifier.NotifyMessageSentAsync(errorDto);



            Logger.LogWarning("Broadcast assistant {NoticeKind} notice. SessionId={SessionId}, MessageKey={MessageKey}",

                isTimeout ? "timeout" : isAvailability ? "unavailable" : "error", sessionId, messageKey);

        }

        catch (Exception noticeEx)

        {

            Logger.LogError(noticeEx, "Failed to broadcast assistant error notice. SessionId={SessionId}", sessionId);

        }

    }



    /// <summary>

    /// Assembles the per-message hooshvare context for an assistant turn. The user message's own

    /// context values (e.g. <c>projectId</c>, <c>calendarId</c>) seed the dictionary, and the

    /// <c>conversation</c> snapshot is layered on top so the runtime sees the full set in a single

    /// <c>hooshvareContext</c> object. A single <see cref="HooshvareRequestContextMetadata.BuildJson"/>

    /// call is used because <see cref="HooshvareRequestContextMetadata.Merge"/> replaces (rather than

    /// merges) the <c>hooshvareContext</c> object — chaining it would silently drop earlier keys.

    /// </summary>

    private static IReadOnlyDictionary<string, string> BuildAssistantRequestContext(ChatAssistantContext context)

    {

        var values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        foreach (var pair in context.UserMessageContext)

        {

            values[pair.Key] = pair.Value;

        }



        values["sessionId"] = context.SessionId.ToString("D");

        values["channel"] = context.Channel;

        return values;

    }

}



/// <summary>

/// Immutable snapshot of everything the assistant handler needs to call the AI service, captured and

/// committed before leaving the read UnitOfWork so the AI call runs without an open DB transaction.

/// </summary>

public sealed record ChatAssistantContext(

    Guid SessionId,

    string UserMessageBody,

    Guid HooshvareId,

    string? WorkspaceName,

    List<HooshvareChatMessageDto> ConversationHistory,

    string Channel,

    IReadOnlyDictionary<string, string> UserMessageContext,

    Guid? SenderUserId,

    Guid? TenantId,

    bool RequiresInboxAssistantAccess,

    List<HooshvareChatContentPartDto> MessageContentParts,

    Guid? ModelConfigurationId,

    string? ReasoningEffort);

