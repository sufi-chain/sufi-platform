using System.Globalization;
using System.Text.Json;

using SufiChain.SufiPlatform.EventBus;

using SufiChain.SufiPlatform.HelpDesk.LiveChat;

using SufiChain.SufiPlatform.HelpDesk.LiveChat.Handoff;

using SufiChain.SufiPlatform.HelpDesk.LiveChat.Inboxes;

using SufiChain.SufiPlatform.HelpDesk.LiveChat.Integration;

using SufiChain.SufiPlatform.HelpDesk.LiveChat.Repositories;

using SufiChain.SufiPlatform.HelpDesk.LiveChat.Sessions;

using SufiChain.SufiPlatform.HelpDesk.LiveChat.Services;

using SufiChain.SufiPlatform.HelpDesk.LiveChat.Localization;

using SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;

using SufiChain.SufiPlatform.SufiCom.Chat.ETOs;

using SufiChain.SufiPlatform.SufiCom.Chat.Messages;

using Microsoft.Extensions.DependencyInjection;

using Microsoft.Extensions.Hosting;

using Microsoft.Extensions.Logging;

using Microsoft.Extensions.Localization;

using SufiChain.SufiPlatform.SufiCom.Chat.Settings;

using Volo.Abp;

using Volo.Abp.Data;

using Volo.Abp.Localization;

using Volo.Abp.DependencyInjection;

using Volo.Abp.EventBus.Distributed;

using SufiChain.SufiPlatform.SufiCom;

using SufiChain.SufiPlatform.SufiAI;

using System.Security.Claims;

using Volo.Abp.Security.Claims;

namespace SufiChain.SufiPlatform.HelpDesk.LiveChat.Ai;



/// <summary>

/// Drives the AI turn for LiveChat sessions in <see cref="HandoffMode.Ai"/> using the inbox

/// configured hooshvare via <see cref="IHooshvareRuntimeAppService"/> (RAG/MCP per hooshvare definition).

/// </summary>

public class LiveChatAiReplyHandler :

    IDistributedEventHandler<ChatMessageSentEto>,

    IDistributedEventHandler<LiveChatHandoffChangedEto>,

    ITransientDependency

{

    private readonly ILiveChatSessionProfileRepository _sessionRepository;

    private readonly IHooshvareRuntimeAppService? _hooshvareRuntime;

    private readonly ILiveChatChatIntegration _chatIntegration;

    private readonly ILiveChatHandoffService _handoffService;

    private readonly ILiveChatAiPolicyGate _aiPolicyGate;

    private readonly ILiveChatInboxResolver _inboxResolver;

    private readonly ILiveChatInboxAiBindingResolver _aiBindingResolver;

    private readonly IStringLocalizer<LiveChatResource> _localizer;

    private readonly IAbpLazyServiceProvider _lazyServiceProvider;

    private readonly IDistributedEventIdempotencyStore _idempotencyStore;

    private readonly ISufiAIMediaResolver? _mediaResolver;

    private readonly ISufiAIAudioService? _audioService;

    private readonly ILiveChatAiTurnQueue _turnQueue;

    private readonly LiveChatPresenceService _presenceService;



    public LiveChatAiReplyHandler(

        ILiveChatSessionProfileRepository sessionRepository,

        IHooshvareRuntimeAppService hooshvareRuntime,

        ILiveChatChatIntegration chatIntegration,

        ILiveChatHandoffService handoffService,

        ILiveChatAiPolicyGate aiPolicyGate,

        ILiveChatInboxResolver inboxResolver,

        ILiveChatInboxAiBindingResolver aiBindingResolver,

        IStringLocalizer<LiveChatResource> localizer,

        IAbpLazyServiceProvider lazyServiceProvider,

        IDistributedEventIdempotencyStore idempotencyStore,

        ISufiAIMediaResolver mediaResolver,

        ISufiAIAudioService audioService,

        ILogger<LiveChatAiReplyHandler> logger,

        ILiveChatAiTurnQueue turnQueue,

        LiveChatPresenceService presenceService)

    {

        _sessionRepository = sessionRepository;

        _hooshvareRuntime = hooshvareRuntime;

        _chatIntegration = chatIntegration;

        _handoffService = handoffService;

        _aiPolicyGate = aiPolicyGate;

        _inboxResolver = inboxResolver;

        _aiBindingResolver = aiBindingResolver;

        _localizer = localizer;

        _lazyServiceProvider = lazyServiceProvider;

        _idempotencyStore = idempotencyStore;

        _mediaResolver = mediaResolver;

        _audioService = audioService;

        _turnQueue = turnQueue;

        _presenceService = presenceService;

        Logger = logger;

    }

    public LiveChatAiReplyHandler(IServiceProvider serviceProvider)
    {
        _sessionRepository = serviceProvider.GetRequiredService<ILiveChatSessionProfileRepository>();
        _hooshvareRuntime = serviceProvider.GetService<IHooshvareRuntimeAppService>();
        _chatIntegration = serviceProvider.GetRequiredService<ILiveChatChatIntegration>();
        _handoffService = serviceProvider.GetRequiredService<ILiveChatHandoffService>();
        _aiPolicyGate = serviceProvider.GetRequiredService<ILiveChatAiPolicyGate>();
        _inboxResolver = serviceProvider.GetRequiredService<ILiveChatInboxResolver>();
        _aiBindingResolver = serviceProvider.GetRequiredService<ILiveChatInboxAiBindingResolver>();
        _localizer = serviceProvider.GetRequiredService<IStringLocalizer<LiveChatResource>>();
        _lazyServiceProvider = serviceProvider.GetRequiredService<IAbpLazyServiceProvider>();
        _idempotencyStore = serviceProvider.GetRequiredService<IDistributedEventIdempotencyStore>();
        _mediaResolver = serviceProvider.GetService<ISufiAIMediaResolver>();
        _audioService = serviceProvider.GetService<ISufiAIAudioService>();
        _turnQueue = serviceProvider.GetRequiredService<ILiveChatAiTurnQueue>();
        _presenceService = serviceProvider.GetRequiredService<LiveChatPresenceService>();
        Logger = serviceProvider.GetRequiredService<ILogger<LiveChatAiReplyHandler>>();
    }



    /// <summary>

    /// sufi-chain#384: LiveChat AI turns serve public visitors, so tool calls run as an explicit

    /// anonymous principal in the session's tenant, never as whatever principal is ambient.

    /// </summary>

    protected virtual IDisposable BeginAnonymousVisitorTurn()

    {

        return _lazyServiceProvider.LazyGetRequiredService<ICurrentPrincipalAccessor>()

            .Change(new ClaimsPrincipal(new ClaimsIdentity()));

    }



    protected ILogger<LiveChatAiReplyHandler> Logger { get; }



    /// <summary>

    /// sufi-chain#386: leave the distributed-event inbox as soon as the visitor message is seen.

    /// The AI call used to run here, inside the inbox transaction, for the whole model round trip

    /// (often 10 s or more). That held the inbox and its row locks, so the next visitor send,

    /// the operator console push and every later event for the tenant waited behind it.

    /// The turn now runs on a per-session lane in its own non-transactional unit of work.

    /// </summary>

    public Task HandleEventAsync(ChatMessageSentEto eventData)

    {

        if (_hooshvareRuntime == null)

        {

            return Task.CompletedTask;

        }

        if (eventData.SenderKind != ChatMessageSenderKind.Visitor)

        {

            Logger.LogInformation(

                "LiveChat AI event skipped because sender is not visitor. MessageId={MessageId}, SenderKind={SenderKind}",

                eventData.MessageId,

                eventData.SenderKind);

            return Task.CompletedTask;

        }



        _turnQueue.Enqueue(

            eventData.SessionId,

            eventData.TenantId,

            LiveChatAiTurnQueue.Copy(eventData),

            static (handler, eto) => handler.ProcessVisitorMessageAsync(eto));

        return Task.CompletedTask;

    }



    /// <summary>Runs one visitor AI turn. Called from <see cref="ILiveChatAiTurnQueue"/>.</summary>

    public virtual async Task ProcessVisitorMessageAsync(ChatMessageSentEto eventData)

    {

        if (_hooshvareRuntime == null)

        {

            return;

        }

        Logger.LogDebug(

            "LiveChat AI message event received. MessageId={MessageId}, ChatSessionId={ChatSessionId}, SenderKind={SenderKind}, TenantId={TenantId}, IsInternal={IsInternal}",

            eventData.MessageId,

            eventData.SessionId,

            eventData.SenderKind,

            eventData.TenantId,

            eventData.IsInternal);



        if (eventData.SenderKind != ChatMessageSenderKind.Visitor)

        {

            Logger.LogInformation(

                "LiveChat AI event skipped because sender is not visitor. MessageId={MessageId}, SenderKind={SenderKind}",

                eventData.MessageId,

                eventData.SenderKind);

            return;

        }



        var profile = await _sessionRepository.FindByChatSessionIdAsync(eventData.SessionId, includeDetails: false);
        if (profile is null || profile.ClosedAt != null)
        {
            Logger.LogInformation(
                "LiveChat AI event skipped because profile is not an open visitor turn. MessageId={MessageId}, ChatSessionId={ChatSessionId}, ProfileFound={ProfileFound}, ClosedAt={ClosedAt}, HandoffMode={HandoffMode}",
                eventData.MessageId,
                eventData.SessionId,
                profile is not null,
                profile?.ClosedAt,
                profile?.HandoffMode);
            return;
        }

        if (profile.HandoffMode == HandoffMode.Operator)
        {
            // HDL-43: after takeover, an Online operator still owns the turn. When that
            // assigned operator is effectively Offline, resume AI (if allowed) or post
            // the offline note once. Waiting-visitor behaviour stays unchanged below.
            if (await IsAssignedOperatorEffectivelyOnlineAsync(profile, CancellationToken.None))
            {
                Logger.LogInformation(
                    "LiveChat AI event skipped because the assigned operator is online. MessageId={MessageId}, ChatSessionId={ChatSessionId}, AssignedOperatorId={AssignedOperatorId}",
                    eventData.MessageId,
                    eventData.SessionId,
                    profile.AssignedOperatorId);
                return;
            }

            var resumed = await TryPromoteOfflineOperatorSessionToAiAsync(profile, CancellationToken.None);
            if (resumed is null)
            {
                if (eventData.Id != Guid.Empty &&
                    !await _idempotencyStore.TryBeginAsync(
                        eventData.Id,
                        eventData.TenantId,
                        handlerKey: nameof(LiveChatAiReplyHandler) + ".OperatorOfflineFallback"))
                {
                    Logger.LogDebug(
                        "Skipping duplicate LiveChat operator-offline fallback. EventId={EventId}, MessageId={MessageId}",
                        eventData.Id,
                        eventData.MessageId);
                    return;
                }

                await SendWaitingFallbackAsync(profile, CancellationToken.None);
                return;
            }

            profile = resumed;
        }
        else if (profile.HandoffMode != HandoffMode.Ai)
        {
            // sufi-chain#576: Waiting used to return here with nothing in the transcript.
            // Promote to the visitor hooshvare when it can answer. Otherwise, if nobody
            // is online, post the offline note once for this waiting session.
            var promoted = await TryPromoteWaitingSessionToAiAsync(profile, CancellationToken.None);
            if (promoted is null)
            {
                if (await IsAnyOperatorOnlineAsync(CancellationToken.None))
                {
                    Logger.LogInformation(
                        "LiveChat waiting session stays queued because an operator is online. SessionProfileId={SessionProfileId}, MessageId={MessageId}",
                        profile.Id,
                        eventData.MessageId);
                    return;
                }

                if (eventData.Id != Guid.Empty &&
                    !await _idempotencyStore.TryBeginAsync(
                        eventData.Id,
                        eventData.TenantId,
                        handlerKey: nameof(LiveChatAiReplyHandler) + ".WaitingFallback"))
                {
                    Logger.LogDebug(
                        "Skipping duplicate LiveChat waiting fallback. EventId={EventId}, MessageId={MessageId}",
                        eventData.Id,
                        eventData.MessageId);
                    return;
                }

                await SendWaitingFallbackAsync(profile, CancellationToken.None);
                return;
            }

            profile = promoted;
        }

        // Claim only after LiveChat owns this turn so ChatAssistant skips cannot starve us.
        if (eventData.Id != Guid.Empty &&
            !await _idempotencyStore.TryBeginAsync(
                eventData.Id,
                eventData.TenantId,
                handlerKey: nameof(LiveChatAiReplyHandler)))
        {
            Logger.LogDebug(
                "Skipping duplicate LiveChat AI event. EventId={EventId}, MessageId={MessageId}",
                eventData.Id,
                eventData.MessageId);
            return;
        }

        await RunAiTurnAsync(profile, eventData, CancellationToken.None);

    }



    /// <summary>

    /// sufi-chain#386: the opening AI greeting also leaves the inbox; see the visitor handler.

    /// </summary>

    public Task HandleEventAsync(LiveChatHandoffChangedEto eventData)

    {

        if (_hooshvareRuntime == null)

        {

            return Task.CompletedTask;

        }

        if (eventData.CurrentMode != HandoffMode.Ai)

        {

            return Task.CompletedTask;

        }



        _turnQueue.Enqueue(

            eventData.ChatSessionId,

            eventData.TenantId,

            LiveChatAiTurnQueue.Copy(eventData),

            static (handler, eto) => handler.ProcessHandoffToAiAsync(eto));

        return Task.CompletedTask;

    }



    /// <summary>Runs the opening AI turn. Called from <see cref="ILiveChatAiTurnQueue"/>.</summary>

    public virtual async Task ProcessHandoffToAiAsync(LiveChatHandoffChangedEto eventData)

    {

        if (_hooshvareRuntime == null)

        {

            return;

        }

        if (eventData.CurrentMode != HandoffMode.Ai)

        {

            return;

        }



        var profile = await _sessionRepository.FindAsync(eventData.SessionProfileId);

        if (profile is null || profile.ClosedAt != null || profile.HandoffMode != HandoffMode.Ai)

        {

            Logger.LogInformation(

                "LiveChat AI opening skipped because profile is not active AI mode. SessionProfileId={SessionProfileId}, ChatSessionId={ChatSessionId}, ProfileFound={ProfileFound}, ClosedAt={ClosedAt}, HandoffMode={HandoffMode}",

                eventData.SessionProfileId,

                eventData.ChatSessionId,

                profile is not null,

                profile?.ClosedAt,

                profile?.HandoffMode);

            return;

        }



        if (eventData.Id != Guid.Empty &&

            !await _idempotencyStore.TryBeginAsync(

                eventData.Id,

                eventData.TenantId,

                handlerKey: nameof(LiveChatAiReplyHandler) + ".Opening"))

        {

            Logger.LogDebug(

                "Skipping duplicate LiveChat AI opening event. EventId={EventId}, SessionProfileId={SessionProfileId}",

                eventData.Id,

                eventData.SessionProfileId);

            return;

        }



        await RunOpeningAiTurnAsync(profile, eventData.PreviousMode, CancellationToken.None);

    }





    protected virtual async Task RunAiTurnAsync(

        LiveChatSessionProfile profile,

        ChatMessageSentEto visitorMessage,

        CancellationToken cancellationToken)

    {

        var inbox = await _inboxResolver.FindByIdAsync(profile.InboxId, cancellationToken);

        if (inbox is null)

        {

            Logger.LogInformation(

                "LiveChat AI turn cannot start because inbox was not resolved. SessionProfileId={SessionProfileId}, InboxId={InboxId}",

                profile.Id,

                profile.InboxId);

            await FallbackAsync(profile, LiveChatHandoffReason.AiDenied, "LiveChat:AiNotConfigured");

            return;

        }



        Logger.LogDebug(

            "LiveChat AI turn started. SessionProfileId={SessionProfileId}, ChatSessionId={ChatSessionId}, InboxId={InboxId}, ProjectId={ProjectId}, InboxHooshvareId={InboxHooshvareId}, EffectiveWorkspaceId={WorkspaceId}, EffectiveWorkspaceName={WorkspaceName}",

            profile.Id,

            profile.ChatSessionId,

            profile.InboxId,

            profile.ProjectId,

            inbox.DefaultAiHooshvareId,

            inbox.AiWorkspaceId,

            inbox.AiWorkspaceDisplayName);



        var policy = await _aiPolicyGate.EvaluateAsync(profile.IsAnonymous, inbox, cancellationToken);

        if (!policy.Allowed)

        {

            Logger.LogInformation(

                "LiveChat AI turn denied by policy gate. SessionProfileId={SessionProfileId} Reason={DenyReason}",

                profile.Id, policy.DenyReason);

            var denyReason = policy.DenyReason ?? nameof(LiveChatHandoffReason.AiDenied);

            await FallbackAsync(profile, LiveChatHandoffReason.AiDenied, ResolvePolicyDenyMessage(denyReason), denyReason);

            return;

        }



        var binding = await _aiBindingResolver.ResolveAsync(

            profile.ProjectId,

            inbox.DefaultAiHooshvareId,

            cancellationToken);



        if (!binding.IsReady || binding.HooshvareId is not Guid hooshvareId || hooshvareId == Guid.Empty)

        {

            LiveChatAiSkipLog.InformationOnce(

                Logger,

                profile.Id,

                "binding-not-ready",

                "LiveChat AI binding is not ready. SessionProfileId={SessionProfileId}, Source={Source}, Readiness={Readiness}, HooshvareId={HooshvareId}, HooshvareName={HooshvareName}, WorkspaceId={WorkspaceId}, WorkspaceName={WorkspaceName}",

                profile.Id,

                binding.Source,

                binding.Readiness,

                binding.HooshvareId,

                binding.HooshvareName,

                binding.WorkspaceId,

                binding.WorkspaceName);

            await FallbackAsync(profile, LiveChatHandoffReason.AiUnavailable, "LiveChat:AiNotConfigured");

            return;

        }



        string query;

        List<HooshvareChatMessageDto> history;

        string? metadataJson;

        List<HooshvareChatContentPartDto> parts;

        CultureInfo? visitorCulture;

        try

        {

            (query, history, metadataJson, parts, visitorCulture) = await BuildHooshvareRequestAsync(

                profile.ChatSessionId,

                visitorMessage.MessageId,

                profile.ProjectId,

                binding.WorkspaceName,

                visitorMessage.AttachmentFileIds,

                cancellationToken);

        }

        catch (BusinessException ex)

        {

            Logger.LogWarning(

                ex,

                "LiveChat AI media resolution/transcription failed. SessionProfileId={SessionProfileId}, ChatSessionId={ChatSessionId}, MessageId={MessageId}, Code={Code}",

                profile.Id,

                profile.ChatSessionId,

                visitorMessage.MessageId,

                ex.Code);

            await FallbackAsync(profile, LiveChatHandoffReason.AiUnavailable, "LiveChat:AiReplyFailed", ex.Code);

            return;

        }

        catch (Exception ex)

        {

            Logger.LogWarning(

                ex,

                "LiveChat AI request construction failed. SessionProfileId={SessionProfileId}, ChatSessionId={ChatSessionId}, MessageId={MessageId}",

                profile.Id,

                profile.ChatSessionId,

                visitorMessage.MessageId);

            await FallbackAsync(profile, LiveChatHandoffReason.AiUnavailable, "LiveChat:AiReplyFailed");

            return;

        }



        if (string.IsNullOrWhiteSpace(query) && parts.Count == 0)

        {

            Logger.LogInformation(

                "LiveChat AI turn skipped because triggering visitor message body is empty. SessionProfileId={SessionProfileId}, TriggeringMessageId={MessageId}",

                profile.Id,

                visitorMessage.MessageId);

            return;

        }

        if (await TryHandOffExplicitHumanRequestAsync(profile, query, cancellationToken))
        {
            return;
        }

        HooshvareRuntimeResultDto result;

        try

        {

            Logger.LogDebug(

                "LiveChat AI invoking hooshvare. SessionProfileId={SessionProfileId}, ChatSessionId={ChatSessionId}, HooshvareId={HooshvareId}, HooshvareName={HooshvareName}, WorkspaceId={WorkspaceId}, WorkspaceName={WorkspaceName}, QueryLength={QueryLength}, HistoryCount={HistoryCount}, HasMetadata={HasMetadata}",

                profile.Id,

                profile.ChatSessionId,

                hooshvareId,

                binding.HooshvareName,

                binding.WorkspaceId,

                binding.WorkspaceName,

                query.Length,

                history.Count,

                !string.IsNullOrWhiteSpace(metadataJson));



            // LiveChat owns transcript writes via SendAiReplyAsync below.

            // Never let the runtime also PersistChatSession (would duplicate visitor + bot messages).

            using (BeginAnonymousVisitorTurn())

            using (var turnCts = await CreateTurnCancellationTokenSourceAsync(cancellationToken))

            using (visitorCulture != null ? CultureHelper.Use(visitorCulture) : null)

            {

                result = await _hooshvareRuntime.SendAsync(new HooshvareRuntimeRequestDto

                {

                    HooshvareId = hooshvareId,

                    Message = query,

                    MessageContentParts = parts,

                    ConversationHistory = history,

                    SessionId = profile.ChatSessionId,

                    PersistChatSession = false,

                    MetadataJson = metadataJson

                }, turnCts.Token);

            }

        }

        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)

        {

            if (IsHostShuttingDown())

            {

                Logger.LogInformation(

                    "LiveChat hooshvare turn was cancelled by shutdown. SessionProfileId={SessionProfileId}, ChatSessionId={ChatSessionId}, HooshvareId={HooshvareId}",

                    profile.Id, profile.ChatSessionId, hooshvareId);

                return;

            }

            Logger.LogWarning(

                "LiveChat hooshvare turn hit the deadline. SessionProfileId={SessionProfileId}, ChatSessionId={ChatSessionId}, HooshvareId={HooshvareId}, DeadlineSeconds={DeadlineSeconds}",

                profile.Id, profile.ChatSessionId, hooshvareId, _resolvedTurnDeadlineSeconds);

            await FallbackAsync(profile, LiveChatHandoffReason.AiUnavailable, "LiveChat:AiReplyFailed");

            return;

        }

        catch (Exception ex)

        {

            Logger.LogWarning(ex, "LiveChat hooshvare turn failed. SessionProfileId={SessionProfileId}", profile.Id);

            await FallbackAsync(profile, LiveChatHandoffReason.AiUnavailable, "LiveChat:AiReplyFailed");

            return;

        }

        if (string.IsNullOrWhiteSpace(result.Message))

        {

            Logger.LogInformation(

                "LiveChat AI hooshvare returned empty message. SessionProfileId={SessionProfileId}, HooshvareId={HooshvareId}, WorkspaceId={WorkspaceId}, WorkspaceName={WorkspaceName}, Model={Model}, TotalTokens={TotalTokens}",

                profile.Id,

                result.HooshvareId,

                result.WorkspaceId,

                result.WorkspaceName,

                result.Model,

                result.TotalTokens);

            await FallbackAsync(profile, LiveChatHandoffReason.AiUnavailable, "LiveChat:ConnectingToAgent");

            return;

        }



        Logger.LogInformation(

            "LiveChat AI hooshvare response received. SessionProfileId={SessionProfileId}, HooshvareId={HooshvareId}, WorkspaceId={WorkspaceId}, WorkspaceName={WorkspaceName}, RagWorkspaceName={RagWorkspaceName}, RagProjectId={RagProjectId}, Model={Model}, MessageLength={MessageLength}, TotalTokens={TotalTokens}, UsedRag={UsedRag}, RetrievedChunkCount={RetrievedChunkCount}, UsedMcp={UsedMcp}",

            profile.Id,

            result.HooshvareId,

            result.WorkspaceId,

            result.WorkspaceName,

            result.ResolvedRagWorkspaceName,

            result.ResolvedRagProjectId,

            result.Model,

            result.Message.Length,

            result.TotalTokens,

            result.UsedRag,

            result.RetrievedChunkCount,

            result.UsedMcp);



        if (!result.UsedRag)

        {

            Logger.LogWarning(

                "LiveChat AI turn completed without retrieved KB chunks. SessionProfileId={SessionProfileId}, HooshvareId={HooshvareId}, ChatWorkspace={WorkspaceName}, RagWorkspaceName={RagWorkspaceName}, RagProjectId={RagProjectId}, RetrievedChunkCount={RetrievedChunkCount}",

                profile.Id,

                result.HooshvareId,

                result.WorkspaceName,

                result.ResolvedRagWorkspaceName,

                result.ResolvedRagProjectId,

                result.RetrievedChunkCount);

        }



        if (!await SessionStillAcceptsAiReplyAsync(profile, cancellationToken))

        {

            return;

        }

        if (LiveChatHumanRequestMatcher.PromisesHandoff(result.Message))
        {
            Logger.LogWarning(
                "LiveChat AI reply promised a human handoff without an explicit visitor request. SessionProfileId={SessionProfileId}, ChatSessionId={ChatSessionId}",
                profile.Id,
                profile.ChatSessionId);
        }

        var workspaceId = binding.WorkspaceId;

        var assistantMessage = await _chatIntegration.SendAiReplyAsync(

            profile.ChatSessionId,

            result.Message,

            workspaceId,

            cancellationToken, result.WebResearch.Used ? new Volo.Abp.Data.ExtraPropertyDictionary { ["webSources"] = result.WebResearch.Sources.Select(source => new { source.Title, source.Url }).ToArray() } : null);



        var repliedAt = DateTime.UtcNow;

        profile.AddHandoffDistributedEvent(new LiveChatAiReplyEto

        {

            Id = Guid.NewGuid(),

            SessionProfileId = profile.Id,

            ChatSessionId = profile.ChatSessionId,

            TenantId = profile.TenantId,

            ChatMessageId = assistantMessage.Id,

            WorkspaceId = workspaceId,

            RepliedAt = repliedAt,

            OccurredAt = repliedAt

        });



        Logger.LogDebug(

            "LiveChat AI reply persisted and event queued. SessionProfileId={SessionProfileId}, ChatSessionId={ChatSessionId}, AssistantMessageId={AssistantMessageId}, WorkspaceId={WorkspaceId}",

            profile.Id,

            profile.ChatSessionId,

            assistantMessage.Id,

            workspaceId);

    }



    protected virtual async Task RunOpeningAiTurnAsync(

        LiveChatSessionProfile profile,

        HandoffMode previousMode,

        CancellationToken cancellationToken)

    {

        var inbox = await _inboxResolver.FindByIdAsync(profile.InboxId, cancellationToken);

        if (inbox is null)

        {

            Logger.LogInformation(

                "LiveChat AI opening cannot start because inbox was not resolved. SessionProfileId={SessionProfileId}, InboxId={InboxId}",

                profile.Id,

                profile.InboxId);

            await FallbackAsync(profile, LiveChatHandoffReason.AiDenied, "LiveChat:AiNotConfigured");

            return;

        }



        var policy = await _aiPolicyGate.EvaluateAsync(profile.IsAnonymous, inbox, cancellationToken);

        if (!policy.Allowed)

        {

            Logger.LogInformation(

                "LiveChat AI opening denied by policy gate. SessionProfileId={SessionProfileId} Reason={DenyReason}",

                profile.Id, policy.DenyReason);

            var denyReason = policy.DenyReason ?? nameof(LiveChatHandoffReason.AiDenied);

            await FallbackAsync(profile, LiveChatHandoffReason.AiDenied, ResolvePolicyDenyMessage(denyReason), denyReason);

            return;

        }



        var binding = await _aiBindingResolver.ResolveAsync(

            profile.ProjectId,

            inbox.DefaultAiHooshvareId,

            cancellationToken);



        if (!binding.IsReady || binding.HooshvareId is not Guid hooshvareId || hooshvareId == Guid.Empty)

        {

            LiveChatAiSkipLog.InformationOnce(

                Logger,

                profile.Id,

                "opening-binding-not-ready",

                "LiveChat AI opening binding is not ready. SessionProfileId={SessionProfileId}, Source={Source}, Readiness={Readiness}, HooshvareId={HooshvareId}",

                profile.Id,

                binding.Source,

                binding.Readiness,

                binding.HooshvareId);

            await FallbackAsync(profile, LiveChatHandoffReason.AiUnavailable, "LiveChat:AiNotConfigured");

            return;

        }



        string query;

        List<HooshvareChatMessageDto> history;

        string? metadataJson;

        CultureInfo? visitorCulture;

        try

        {

            (query, history, metadataJson, _, visitorCulture) = await BuildHooshvareRequestAsync(

                profile.ChatSessionId,

                triggeringMessageId: Guid.Empty,

                profile.ProjectId,

                binding.WorkspaceName,

                Array.Empty<Guid>(),

                cancellationToken,

                openingTurn: true,

                resumeFromOperator: previousMode == HandoffMode.Operator);

        }

        catch (Exception ex)

        {

            Logger.LogWarning(

                ex,

                "LiveChat AI opening request construction failed. SessionProfileId={SessionProfileId}, ChatSessionId={ChatSessionId}",

                profile.Id,

                profile.ChatSessionId);

            await FallbackAsync(profile, LiveChatHandoffReason.AiUnavailable, "LiveChat:AiReplyFailed");

            return;

        }



        HooshvareRuntimeResultDto result;

        try

        {

            using (BeginAnonymousVisitorTurn())

            using (var turnCts = await CreateTurnCancellationTokenSourceAsync(cancellationToken))

            using (visitorCulture != null ? CultureHelper.Use(visitorCulture) : null)

            {

                result = await _hooshvareRuntime.SendAsync(new HooshvareRuntimeRequestDto

                {

                    HooshvareId = hooshvareId,

                    Message = query,

                    ConversationHistory = history,

                    SessionId = profile.ChatSessionId,

                    PersistChatSession = false,

                    MetadataJson = metadataJson

                }, turnCts.Token);

            }

        }

        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)

        {

            if (IsHostShuttingDown())

            {

                Logger.LogInformation(

                    "LiveChat AI opening was cancelled by shutdown. SessionProfileId={SessionProfileId}, ChatSessionId={ChatSessionId}, HooshvareId={HooshvareId}",

                    profile.Id, profile.ChatSessionId, hooshvareId);

                return;

            }

            Logger.LogWarning(

                "LiveChat AI opening hit the deadline. SessionProfileId={SessionProfileId}, ChatSessionId={ChatSessionId}, HooshvareId={HooshvareId}, DeadlineSeconds={DeadlineSeconds}",

                profile.Id, profile.ChatSessionId, hooshvareId, _resolvedTurnDeadlineSeconds);

            await SendOpeningFailureMessageAsync(profile, cancellationToken);

            return;

        }

        catch (Exception ex)

        {

            Logger.LogWarning(ex, "LiveChat AI opening hooshvare turn failed. SessionProfileId={SessionProfileId}", profile.Id);

            await SendOpeningFailureMessageAsync(profile, cancellationToken);

            return;

        }



        if (string.IsNullOrWhiteSpace(result.Message))

        {

            Logger.LogInformation(

                "LiveChat AI opening returned empty message. SessionProfileId={SessionProfileId}, HooshvareId={HooshvareId}",

                profile.Id,

                result.HooshvareId);

            await SendOpeningFailureMessageAsync(profile, cancellationToken);

            return;

        }



        if (!await SessionStillAcceptsAiReplyAsync(profile, cancellationToken))

        {

            return;

        }

        var assistantMessage = await _chatIntegration.SendAiReplyAsync(

            profile.ChatSessionId,

            result.Message,

            binding.WorkspaceId,

            cancellationToken, result.WebResearch.Used ? new Volo.Abp.Data.ExtraPropertyDictionary { ["webSources"] = result.WebResearch.Sources.Select(source => new { source.Title, source.Url }).ToArray() } : null);



        var repliedAt = DateTime.UtcNow;

        profile.AddHandoffDistributedEvent(new LiveChatAiReplyEto

        {

            Id = Guid.NewGuid(),

            SessionProfileId = profile.Id,

            ChatSessionId = profile.ChatSessionId,

            TenantId = profile.TenantId,

            ChatMessageId = assistantMessage.Id,

            WorkspaceId = binding.WorkspaceId,

            RepliedAt = repliedAt,

            OccurredAt = repliedAt

        });



        Logger.LogDebug(

            "LiveChat AI opening persisted. SessionProfileId={SessionProfileId}, AssistantMessageId={AssistantMessageId}",

            profile.Id,

            assistantMessage.Id);

    }



    protected virtual async Task SendOpeningFailureMessageAsync(

        LiveChatSessionProfile profile,

        CancellationToken cancellationToken)

    {

        try

        {

            var failed = await LocalizeForVisitorAsync(profile.ChatSessionId, "LiveChat:AiReplyFailed", cancellationToken);

            await _chatIntegration.SendSystemMessageAsync(profile.ChatSessionId, failed, cancellationToken);

        }

        catch (Exception ex)

        {

            Logger.LogWarning(ex, "LiveChat opening fallback system message failed. SessionProfileId={SessionProfileId}", profile.Id);

        }

    }



    /// <summary>

    /// 9.4 (sufi-chain#340): a slow model can finish after the visitor closed the session or an

    /// operator took over. Drop the reply instead of posting it into that session.

    /// </summary>

    protected virtual async Task<bool> SessionStillAcceptsAiReplyAsync(

        LiveChatSessionProfile profile,

        CancellationToken cancellationToken)

    {

        var current = await _sessionRepository.FindByChatSessionIdAsync(

            profile.ChatSessionId,

            includeDetails: false,

            cancellationToken);



        if (current is null || current.ClosedAt != null || current.HandoffMode != HandoffMode.Ai)

        {

            Logger.LogInformation(

                "LiveChat AI reply dropped because the session no longer accepts AI. SessionProfileId={SessionProfileId}, ChatSessionId={ChatSessionId}, ClosedAt={ClosedAt}, HandoffMode={HandoffMode}",

                profile.Id,

                profile.ChatSessionId,

                current?.ClosedAt,

                current?.HandoffMode);

            return false;

        }



        return true;

    }



    /// <summary>
    /// Test hook. A positive value is the deadline and skips <see cref="ChatSettingNames.Ai.TurnTimeoutSeconds"/>.
    /// Zero reads that setting. The setting default is also zero, which arms no total cap (sufi-chain#551).
    /// </summary>
    protected virtual int GetTurnDeadlineSeconds() => 0;

    private int _resolvedTurnDeadlineSeconds;

    protected virtual async Task<int> ResolveTurnDeadlineSecondsAsync()
    {
        var forced = GetTurnDeadlineSeconds();
        if (forced > 0)
        {
            return forced;
        }

        var settings = _lazyServiceProvider.LazyGetService<Volo.Abp.Settings.ISettingProvider>();
        if (settings == null)
        {
            return 0;
        }

        return ChatAssistantTurnBudget.FromSetting(
            await settings.GetOrNullAsync(ChatSettingNames.Ai.TurnTimeoutSeconds));
    }

    /// <summary>
    /// Links the caller's token and ApplicationStopping. A positive deadline cancels the turn.
    /// Shutdown still ends the turn without a fallback. Always dispose the returned CTS.
    /// </summary>
    protected virtual async Task<CancellationTokenSource> CreateTurnCancellationTokenSourceAsync(CancellationToken cancellationToken)

    {

        var lifetime = _lazyServiceProvider.LazyGetService<IHostApplicationLifetime>();

        var cts = CancellationTokenSource.CreateLinkedTokenSource(

            lifetime?.ApplicationStopping ?? CancellationToken.None,

            cancellationToken);

        _resolvedTurnDeadlineSeconds = await ResolveTurnDeadlineSecondsAsync();

        if (_resolvedTurnDeadlineSeconds > 0)

        {

            cts.CancelAfter(TimeSpan.FromSeconds(_resolvedTurnDeadlineSeconds));

        }

        return cts;

    }

    private bool IsHostShuttingDown()

    {

        return _lazyServiceProvider.LazyGetService<IHostApplicationLifetime>()?.ApplicationStopping.IsCancellationRequested == true;

    }



    /// <summary>
    /// A queued visitor message can still be answered by the inbox hooshvare.
    /// Returns the promoted profile, or null when AI must not take the turn.
    /// </summary>
    protected virtual async Task<LiveChatSessionProfile?> TryPromoteWaitingSessionToAiAsync(
        LiveChatSessionProfile profile,
        CancellationToken cancellationToken)
    {
        if (profile.HandoffMode != HandoffMode.Waiting)
        {
            return null;
        }

        return await TryPromoteSessionToAiAsync(profile, waiting: true, cancellationToken);
    }

    /// <summary>
    /// HDL-43: when the assigned operator is Offline, resume AI for an Operator-owned
    /// session when the inbox and LiveChatAiHandoff feature allow it.
    /// </summary>
    protected virtual async Task<LiveChatSessionProfile?> TryPromoteOfflineOperatorSessionToAiAsync(
        LiveChatSessionProfile profile,
        CancellationToken cancellationToken)
    {
        if (profile.HandoffMode != HandoffMode.Operator)
        {
            return null;
        }

        return await TryPromoteSessionToAiAsync(profile, waiting: false, cancellationToken);
    }

    protected virtual async Task<LiveChatSessionProfile?> TryPromoteSessionToAiAsync(
        LiveChatSessionProfile profile,
        bool waiting,
        CancellationToken cancellationToken)
    {
        var inbox = await _inboxResolver.FindByIdAsync(profile.InboxId, cancellationToken);
        if (inbox is not { AiEnabled: true })
        {
            LiveChatAiSkipLog.InformationOnce(
                Logger,
                profile.Id,
                "inbox-ai-off",
                waiting
                    ? "LiveChat waiting session stays queued because inbox AI is off. SessionProfileId={SessionProfileId}, InboxId={InboxId}"
                    : "LiveChat operator-offline session keeps Operator mode because inbox AI is off. SessionProfileId={SessionProfileId}, InboxId={InboxId}",
                profile.Id,
                profile.InboxId);
            return null;
        }

        var policy = await _aiPolicyGate.EvaluateAsync(profile.IsAnonymous, inbox, cancellationToken);
        if (!policy.Allowed)
        {
            Logger.LogInformation(
                waiting
                    ? "LiveChat waiting session stays queued because AI policy denied the turn. SessionProfileId={SessionProfileId}, Reason={DenyReason}"
                    : "LiveChat operator-offline session keeps Operator mode because AI policy denied the turn. SessionProfileId={SessionProfileId}, Reason={DenyReason}",
                profile.Id,
                policy.DenyReason);
            return null;
        }

        var binding = await _aiBindingResolver.ResolveAsync(
            profile.ProjectId,
            inbox.DefaultAiHooshvareId,
            cancellationToken);
        if (!binding.IsReady ||
            binding.HooshvareId is not Guid hooshvareId ||
            hooshvareId == Guid.Empty ||
            binding.WorkspaceId == Guid.Empty)
        {
            LiveChatAiSkipLog.InformationOnce(
                Logger,
                profile.Id,
                "hooshvare-not-ready",
                waiting
                    ? "LiveChat waiting session stays queued because the visitor hooshvare is not ready. SessionProfileId={SessionProfileId}, Readiness={Readiness}"
                    : "LiveChat operator-offline session keeps Operator mode because the visitor hooshvare is not ready. SessionProfileId={SessionProfileId}, Readiness={Readiness}",
                profile.Id,
                binding.Readiness);
            return null;
        }

        try
        {
            var promoted = await _handoffService.TransferToAiAsync(
                profile.Id,
                binding.WorkspaceId,
                cancellationToken: cancellationToken);
            Logger.LogInformation(
                waiting
                    ? "LiveChat promoted a waiting visitor session to AI. SessionProfileId={SessionProfileId}, WorkspaceId={WorkspaceId}"
                    : "LiveChat resumed an operator-offline session with AI. SessionProfileId={SessionProfileId}, WorkspaceId={WorkspaceId}",
                profile.Id,
                binding.WorkspaceId);
            return promoted;
        }
        catch (Exception ex)
        {
            Logger.LogWarning(
                ex,
                waiting
                    ? "LiveChat could not promote a waiting visitor session to AI. SessionProfileId={SessionProfileId}"
                    : "LiveChat could not resume an operator-offline session with AI. SessionProfileId={SessionProfileId}",
                profile.Id);
            return null;
        }
    }

    /// <summary>
    /// Effectively-online operators (stale heartbeats count as offline). Away and Busy
    /// are not online, so they do not suppress the note.
    /// </summary>
    protected virtual async Task<bool> IsAnyOperatorOnlineAsync(CancellationToken cancellationToken)
    {
        var online = await _presenceService.GetOnlineOperatorsAsync(cancellationToken: cancellationToken);
        return online.Count > 0;
    }

    /// <summary>
    /// True when the assigned operator's presence is effectively Online (stale heartbeats count Offline).
    /// </summary>
    protected virtual async Task<bool> IsAssignedOperatorEffectivelyOnlineAsync(
        LiveChatSessionProfile profile,
        CancellationToken cancellationToken)
    {
        if (profile.AssignedOperatorId is not Guid operatorId || operatorId == Guid.Empty)
        {
            return false;
        }

        var grace = TimeSpan.FromMinutes(5);
        var now = DateTime.UtcNow;
        if (profile.LastHandoffAt is DateTime handoffAt && now - handoffAt < grace)
        {
            return true;
        }

        if (profile.LastActivityAt is DateTime activityAt && now - activityAt < grace)
        {
            return true;
        }

        var online = await _presenceService.GetOnlineOperatorsAsync(
            new[] { operatorId },
            cancellationToken);
        return online.Contains(operatorId);
    }

    /// <summary>
    /// A typed request for a person never reaches the model. The visitor sees the connecting
    /// note in their culture, or the one offline note when nobody is online.
    /// </summary>
    protected virtual async Task<bool> TryHandOffExplicitHumanRequestAsync(
        LiveChatSessionProfile profile,
        string query,
        CancellationToken cancellationToken)
    {
        if (!LiveChatHumanRequestMatcher.IsExplicitRequest(query))
        {
            return false;
        }

        await FallbackAsync(profile, LiveChatHandoffReason.VisitorRequested, "LiveChat:ConnectingToAgent", cancellationToken: cancellationToken);
        return true;
    }

    /// <summary>
    /// Posts the offline note in the visitor's culture. A later message in the same
    /// chat does not post it again. No model call and no wait.
    /// </summary>
    protected virtual async Task SendWaitingFallbackAsync(
        LiveChatSessionProfile profile,
        CancellationToken cancellationToken)
    {
        var message = await LocalizeForVisitorAsync(profile.ChatSessionId, "LiveChat:OfflineNote", cancellationToken);
        if (await OfflineNoteAlreadyPostedAsync(profile.ChatSessionId, message, cancellationToken))
        {
            Logger.LogInformation(
                "LiveChat offline note already posted for this waiting session. SessionProfileId={SessionProfileId}",
                profile.Id);
            return;
        }

        try
        {
            await _chatIntegration.SendSystemMessageAsync(profile.ChatSessionId, message, cancellationToken);
        }
        catch (Exception ex)
        {
            Logger.LogWarning(
                ex,
                "LiveChat waiting fallback message failed. SessionProfileId={SessionProfileId}",
                profile.Id);
        }
    }

    protected virtual async Task<bool> OfflineNoteAlreadyPostedAsync(
        Guid chatSessionId,
        string note,
        CancellationToken cancellationToken)
    {
        var transcript = await _chatIntegration.ExportTranscriptAsync(
            chatSessionId,
            includeInternal: false,
            cancellationToken);
        return transcript.Messages.Any(message =>
            message.SenderKind == ChatMessageSenderKind.System &&
            string.Equals(message.Body, note, StringComparison.Ordinal));
    }

    protected virtual async Task<string> LocalizeForVisitorAsync(
        Guid chatSessionId,
        string key,
        CancellationToken cancellationToken)
    {
        try
        {
            var transcript = await _chatIntegration.ExportTranscriptAsync(
                chatSessionId,
                includeInternal: false,
                cancellationToken);
            var visitorCulture = ResolveVisitorCulture(transcript.Session?.ExtraProperties);
            using (visitorCulture != null ? CultureHelper.Use(visitorCulture) : null)
            {
                return L(key);
            }
        }
        catch (Exception ex)
        {
            Logger.LogDebug(
                ex,
                "LiveChat fallback localization could not read the visitor culture. ChatSessionId={ChatSessionId}",
                chatSessionId);
            return L(key);
        }
    }

    protected virtual async Task FallbackAsync(

        LiveChatSessionProfile profile,

        LiveChatHandoffReason reason,

        string fallbackMessage,

        string? detail = null,

        CancellationToken cancellationToken = default)

    {

        var message = await LocalizeForVisitorAsync(profile.ChatSessionId, fallbackMessage, cancellationToken);
        if (!await IsAnyOperatorOnlineAsync(cancellationToken))
        {
            // Nobody can take the queue. One leave-a-message note, in the visitor's culture, instead of a generic AI failure.
            message = await LocalizeForVisitorAsync(profile.ChatSessionId, "LiveChat:OfflineNote", cancellationToken);
            if (await OfflineNoteAlreadyPostedAsync(profile.ChatSessionId, message, cancellationToken))
            {
                message = string.Empty;
            }
        }

        if (!string.IsNullOrWhiteSpace(message))
        {
            try
            {
                await _chatIntegration.SendSystemMessageAsync(profile.ChatSessionId, message, cancellationToken);
            }
            catch (Exception ex)
            {
                Logger.LogWarning(ex, "LiveChat fallback system message failed. SessionProfileId={SessionProfileId}", profile.Id);
            }
        }



        await _handoffService.ReturnToWaitingAsync(profile.Id, reason, cancellationToken: cancellationToken);



        var reasonText = !string.IsNullOrWhiteSpace(detail) ? detail : reason.ToString();

        var deniedAt = DateTime.UtcNow;

        profile.AddHandoffDistributedEvent(new LiveChatAiDeniedEto

        {

            Id = Guid.NewGuid(),

            SessionProfileId = profile.Id,

            ChatSessionId = profile.ChatSessionId,

            TenantId = profile.TenantId,

            Reason = reasonText,

            DeniedAt = deniedAt,

            OccurredAt = deniedAt

        });

    }



    protected virtual async Task<(string Query, List<HooshvareChatMessageDto> History, string? MetadataJson, List<HooshvareChatContentPartDto> Parts, CultureInfo? VisitorCulture)> BuildHooshvareRequestAsync(

        Guid chatSessionId,

        Guid triggeringMessageId,

        Guid projectId,

        string? workspaceName,

        IReadOnlyCollection<Guid> attachmentFileIds,

        CancellationToken cancellationToken,

        bool openingTurn = false,

        bool resumeFromOperator = false)

    {

        var transcript = await _chatIntegration.ExportTranscriptAsync(chatSessionId, includeInternal: false, cancellationToken);

        var ordered = transcript.Messages

            .Where(m => !m.IsInternal)

            .OrderByDescending(m => m.CreationTime)

            .Take(20)

            .OrderBy(m => m.CreationTime)

            .ToList();

        var triggering = triggeringMessageId == Guid.Empty

            ? null

            : ordered.FirstOrDefault(m => m.Id == triggeringMessageId);

        var query = triggering?.Body ?? string.Empty;

        IReadOnlyList<SufiAIMedia> media = Array.Empty<SufiAIMedia>();

        if (_mediaResolver != null)

        {

            media = await _mediaResolver.ResolveAsync(

                attachmentFileIds,

                new SufiAIMediaResolutionContext

                {

                    TenantId = triggering?.TenantId ?? transcript.Session.TenantId,

                    SessionId = chatSessionId,

                    AllowOperatorGallery = false

                },

                cancellationToken);

        }

        foreach (var item in media.Where(x => x.Kind == SufiAIMediaKind.Audio))

        {

            if (_audioService == null)

            {

                continue;

            }

            var transcription = await _audioService.TranscribeAsync(new SufiAITranscriptionRequest

            {

                WorkspaceName = workspaceName ?? string.Empty,

                AudioData = item.Bytes,

                AudioFormat = item.MimeType.Contains('/') ? item.MimeType[(item.MimeType.IndexOf('/') + 1)..] : "mp3"

            }, cancellationToken);

            if (string.IsNullOrWhiteSpace(transcription.Text))

                throw new BusinessException(SufiAIMediaErrorCodes.TranscriptionFailed);

            query = string.IsNullOrWhiteSpace(query) ? transcription.Text : query + "\n" + transcription.Text;

        }

        var parts = media.Where(x => x.Kind == SufiAIMediaKind.Image)

            .Select(x => new HooshvareChatContentPartDto

            {

                Type = "image",

                MimeType = x.MimeType,

                DataUrl = $"data:{x.MimeType};base64,{Convert.ToBase64String(x.Bytes)}"

            }).ToList();

        var metadataJson = HooshvareRequestContextMetadata.MergeMetadata(

            SerializeExtraProperties(transcript.Session.ExtraProperties),

            triggering == null ? null : SerializeExtraProperties(triggering.ExtraProperties));

        metadataJson = HooshvareRequestContextMetadata.Merge(

            metadataJson,

            new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)

            {

                ["projectId"] = projectId.ToString("D"),

                ["sessionId"] = chatSessionId.ToString("D"),

                ["conversation"] = JsonSerializer.Serialize(new

                {

                    SessionId = chatSessionId

                })

            });

        metadataJson = await EnrichHooshvareMetadataAsync(metadataJson, cancellationToken);

        var visitorCulture = ResolveVisitorCulture(transcript.Session.ExtraProperties);
        metadataJson = EnsureVisitorLanguage(metadataJson, visitorCulture);

        if (openingTurn)

        {

            var hasHumanHistory = ordered.Any(m =>

                m.SenderKind is ChatMessageSenderKind.Operator or ChatMessageSenderKind.Visitor);

            // sufi-chain#386: build the opening prompt in the visitor's culture. The AI turn runs
            // in a background worker whose culture is invariant, so without this the Persian
            // widget received an English greeting. A background worker's culture is per-async-flow,
            // so the scope only affects this turn.
            // A session with no stamped culture (older widget, public API without Culture) must
            // still greet the visitor: CultureHelper.Use(null) throws, which used to fail the
            // opening turn and drop the session back into the queue.
            using (visitorCulture != null ? CultureHelper.Use(visitorCulture) : null)
            {

                query = LiveChatAiOpeningPrompt.Build(_localizer, metadataJson, resumeFromOperator || hasHumanHistory);

            }

            parts = new List<HooshvareChatContentPartDto>();

        }



        var history = ordered

            .Where(m => openingTurn || m.Id != triggeringMessageId)

            .Select(m => new HooshvareChatMessageDto

            {

                Role = MapHistoryRole(m.SenderKind),

                Content = FormatHistoryContent(m)

            })

            .ToList();



        Logger.LogDebug(

            "LiveChat AI request built from transcript. ChatSessionId={ChatSessionId}, TriggeringMessageId={TriggeringMessageId}, OpeningTurn={OpeningTurn}, TranscriptCount={TranscriptCount}, HistoryCount={HistoryCount}, QueryLength={QueryLength}, HasMetadata={HasMetadata}",

            chatSessionId,

            triggeringMessageId,

            openingTurn,

            transcript.Messages.Count,

            history.Count,

            query.Length,

            !string.IsNullOrWhiteSpace(metadataJson));



        return (query, history, metadataJson, parts, visitorCulture);

    }



    protected virtual string MapHistoryRole(ChatMessageSenderKind senderKind) =>

        senderKind switch

        {

            ChatMessageSenderKind.Assistant => "assistant",

            ChatMessageSenderKind.System => "system",

            _ => "user"

        };



    protected virtual string FormatHistoryContent(ChatMessageDto message)

    {

        var body = message.Body ?? string.Empty;

        return message.SenderKind switch

        {

            ChatMessageSenderKind.Operator => "[Operator] " + body,

            ChatMessageSenderKind.Visitor => "[Visitor] " + body,

            _ => body

        };

    }



    protected virtual string? SerializeExtraProperties(

        IReadOnlyDictionary<string, object?> extraProperties)

    {

        if (extraProperties.Count == 0)

        {

            return null;

        }



        var serialized = JsonSerializer.Serialize(extraProperties);

        var contextValues = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        foreach (var key in LiveChatHooshvareInvitationContextHelper.ContextKeys)

        {

            if (!extraProperties.TryGetValue(key, out var value) || value == null)

            {

                continue;

            }



            var text = Convert.ToString(value, System.Globalization.CultureInfo.InvariantCulture);

            if (!string.IsNullOrWhiteSpace(text))

            {

                contextValues[key] = text;

            }

        }



        return contextValues.Count == 0

            ? serialized

            : HooshvareRequestContextMetadata.Merge(serialized, contextValues);

    }



    /// <summary>
    /// Reads the culture the visitor widget was rendered in from the Chat session's extra
    /// properties (stamped at session start). Returns null when the session predates the
    /// stamp or the tag cannot be resolved, which keeps the previous (English) behaviour.
    /// sufi-chain#386.
    /// </summary>
    protected virtual CultureInfo? ResolveVisitorCulture(ExtraPropertyDictionary? extraProperties)
    {
        if (extraProperties == null ||
            !extraProperties.TryGetValue(LiveChatConsts.LiveChatVisitorCultureKey, out var raw) ||
            raw == null)
        {
            return null;
        }

        // Use ToString(): after a persistence round-trip the value can be a JsonElement.
        var normalized = LiveChatSessionProfile.NormalizeCulture(raw.ToString());
        if (normalized == null)
        {
            return null;
        }

        try
        {
            return CultureInfo.GetCultureInfo(normalized);
        }
        catch (CultureNotFoundException)
        {
            // An unknown tag must not break the AI turn; fall back to the previous behaviour.
            Logger.LogDebug(
                "LiveChat AI opening prompt ignored an unresolvable visitor culture. Culture={Culture}",
                normalized);
            return null;
        }
    }

    protected virtual async Task<string?> EnrichHooshvareMetadataAsync(
        string? metadataJson,

        CancellationToken cancellationToken)

    {

        var parsed = HooshvareRequestContextMetadata.TryParseContext(metadataJson);

        if (LiveChatHooshvareInvitationContextHelper.HasRichContactContext(parsed))

        {

            return metadataJson;

        }



        if (!LiveChatHooshvareInvitationContextHelper.TryGetInvitationToken(parsed, out var invitationToken))

        {

            return metadataJson;

        }



        var bridge = _lazyServiceProvider.LazyGetService<ILiveChatCrmInvitationBridgeAppService>();

        if (bridge == null)

        {

            Logger.LogInformation(

                "LiveChat AI hooshvare context has invitation token but CRM bridge is not registered.");

            return metadataJson;

        }



        try

        {

            var invitation = await bridge.ValidateInvitationAsync(invitationToken);

            var enriched = HooshvareRequestContextMetadata.Merge(

                metadataJson,

                LiveChatHooshvareInvitationContextHelper.BuildContextValues(invitation));



            Logger.LogDebug(

                "LiveChat AI hooshvare context enriched from invitation token. HasContactId={HasContactId}, HasContactName={HasContactName}, HasCategory={HasCategory}",

                invitation.ContactId != Guid.Empty,

                !string.IsNullOrWhiteSpace(invitation.DisplayName),

                !string.IsNullOrWhiteSpace(invitation.Category));



            return enriched;

        }

        catch (Exception ex)

        {

            Logger.LogWarning(ex, "LiveChat AI failed to enrich hooshvare context from invitation token.");

            return metadataJson;

        }

    }



    protected virtual string? EnsureVisitorLanguage(string? metadataJson, CultureInfo? visitorCulture)
    {
        if (visitorCulture == null)
        {
            return metadataJson;
        }

        var context = new Dictionary<string, string>(
            HooshvareRequestContextMetadata.TryParseContext(metadataJson),
            StringComparer.OrdinalIgnoreCase);
        if (context.ContainsKey(LiveChatHooshvareInvitationContextHelper.VisitorLanguageKey))
        {
            return metadataJson;
        }

        context[LiveChatHooshvareInvitationContextHelper.VisitorLanguageKey] = visitorCulture.TwoLetterISOLanguageName;
        return HooshvareRequestContextMetadata.Merge(metadataJson, context);
    }

    protected virtual string L(string key) => _localizer[key].Value;



    protected virtual string ResolvePolicyDenyMessage(string denyReason)

    {

        var key = $"LiveChat:AiPolicy:{denyReason}";

        var localized = _localizer[key].Value;

        return string.Equals(localized, key, StringComparison.Ordinal)

            ? "LiveChat:AiUnavailable"

            : key;

    }

}

