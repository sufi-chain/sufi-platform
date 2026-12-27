using SufiChain.SufiPlatform.SufiWorks.LiveChat.Automation;
using SufiChain.SufiPlatform.SufiWorks.LiveChat.Inboxes;
using SufiChain.SufiPlatform.SufiWorks.LiveChat.Repositories;
using SufiChain.SufiPlatform.SufiWorks.LiveChat.Sessions;
using SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;
using SufiChain.SufiPlatform.SufiWorks.LiveChat.Integration;
using SufiChain.SufiPlatform.SufiCom;
using SufiChain.SufiPlatform.SufiCom.BusinessChannels;
using SufiChain.SufiPlatform.SufiCom.Chat.AiUsage;
using SufiChain.SufiPlatform.SufiCom.Chat.ETOs;
using SufiChain.SufiPlatform.SufiCom.Chat.Participants;
using SufiChain.SufiPlatform.SufiCom.Chat.Realtime;
using SufiChain.SufiPlatform.SufiCom.Chat.Sessions;
using SufiChain.SufiPlatform.SufiCom.Chat.Usage;
using SufiChain.SufiPlatform;
using SufiChain.SufiPlatform.Application.Services;
using Volo.Abp.DependencyInjection;
using Volo.Abp.EventBus.Distributed;
using Volo.Abp.Guids;
using SufiChain.SufiPlatform.SufiCom.Chat;
using SufiChain.SufiPlatform.SufiForms.Integration;
using Microsoft.Extensions.Logging;

namespace SufiChain.SufiPlatform.SufiWorks.LiveChat.Integration;

/// <summary>
/// Default session starter. Creates the Chat-owned session and the LiveChat profile in a
/// single flow, then dispatches the initial handoff strategy. Stamps the inbox id in Chat
/// session metadata so the link is explicit and auditable.
/// </summary>
public class LiveChatSessionStarter : SufiApplicationService, ILiveChatSessionStarter, ITransientDependency
{
    private readonly ChatSessionManager _chatSessionManager;
    private readonly IChatSessionRepository _chatSessionRepository;
    private readonly IChatParticipantRepository _chatParticipantRepository;
    private readonly IChatUsageGuard _chatUsageGuard;
    private readonly IChatRealtimeNotifier _chatRealtimeNotifier;
    private readonly IDistributedEventBus _distributedEventBus;
    private readonly ILiveChatInboxResolver _inboxResolver;
    private readonly ILiveChatSessionProfileRepository _sessionRepository;
    private readonly ILiveChatHandoffOrchestrator _handoffOrchestrator;

    public LiveChatSessionStarter(
        ChatSessionManager chatSessionManager,
        IChatSessionRepository chatSessionRepository,
        IChatParticipantRepository chatParticipantRepository,
        IChatUsageGuard chatUsageGuard,
        IChatRealtimeNotifier chatRealtimeNotifier,
        IDistributedEventBus distributedEventBus,
        ILiveChatInboxResolver inboxResolver,
        ILiveChatSessionProfileRepository sessionRepository,
        ILiveChatHandoffOrchestrator handoffOrchestrator)
    {
        _chatSessionManager = chatSessionManager;
        _chatSessionRepository = chatSessionRepository;
        _chatParticipantRepository = chatParticipantRepository;
        _chatUsageGuard = chatUsageGuard;
        _chatRealtimeNotifier = chatRealtimeNotifier;
        _distributedEventBus = distributedEventBus;
        _inboxResolver = inboxResolver;
        _sessionRepository = sessionRepository;
        _handoffOrchestrator = handoffOrchestrator;
    }

    public virtual async Task<LiveChatSessionProfile> StartForVisitorAsync(
        string inboxEmbedToken,
        string? visitorDisplayName,
        bool isAnonymous,
        string? anonymousVisitorId = null,
        string? invitationToken = null,
        LiveChatCrmInvitationContextDto? visitorContactContext = null,
        string? visitorCulture = null,
        bool forceWaitingHandoff = false,
        LiveChatSessionIntakeLink? intake = null,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(inboxEmbedToken))
        {
            throw new BusinessException(LiveChatErrorCodes.InboxNotFound);
        }

        var inbox = await _inboxResolver.FindByEmbedTokenAsync(inboxEmbedToken, cancellationToken)
            ?? throw new BusinessException(LiveChatErrorCodes.InboxNotFound);

        if (isAnonymous && !inbox.AllowAnonymous)
        {
            throw new BusinessException(LiveChatErrorCodes.AnonymousNotAllowed);
        }

        LiveChatCrmInvitationContextDto? invitationContext = visitorContactContext;
        if (!string.IsNullOrWhiteSpace(invitationToken))
        {
            var bridge = LazyServiceProvider.LazyGetService<ILiveChatCrmInvitationBridgeAppService>();
            if (bridge == null)
            {
                Logger.LogWarning(
                    "LiveChat session start received an invitation token but the CRM invitation bridge is not registered. Contact context will not be stored on session metadata.");
            }
            else
            {
                invitationContext = await bridge.ValidateInvitationAsync(invitationToken);
                visitorDisplayName = invitationContext.DisplayName;
            }
        }
        else if (visitorContactContext != null && !string.IsNullOrWhiteSpace(visitorContactContext.DisplayName))
        {
            visitorDisplayName = visitorContactContext.DisplayName;
        }

        var workspaceId = inbox.AiWorkspaceId ?? Guid.Empty;
        var hooshvareId = inbox.DefaultAiHooshvareId;
        if (anonymousVisitorId.IsNullOrWhiteSpace())
        {
            anonymousVisitorId = GuidGenerator.Create().ToString("N");
        }

        var accessMode = isAnonymous ? AccessMode.PublicAnonymous : AccessMode.PublicAuthenticated;
        var conversationKind = ConversationKind.Support;
        var channelOrigin = ChannelOrigin.Widget;
        var usageResult = await _chatUsageGuard.CheckCanStartSessionAsync(new ChatStartSessionContext
        {
            TenantId = CurrentTenant.Id,
            UserId = CurrentUser.Id,
            AnonymousVisitorId = isAnonymous ? anonymousVisitorId : null,
            AccessMode = accessMode,
            ConversationKind = conversationKind,
            ChannelOrigin = channelOrigin
        }, cancellationToken);

        EnsureUsageAllowed(usageResult);

        var chatSession = await _chatSessionManager.CreateAsync(
            visitorDisplayName,
            accessMode,
            conversationKind,
            channelOrigin);
        chatSession.SetAssistantContext(
            workspaceId,
            inbox.AiWorkspaceDisplayName,
            hooshvareId,
            externalOrchestration: true,
            origin: ChatSessionOrigin.Contextual);

        // sufi-chain#386: remember the widget's culture on the Chat session so the AI turn
        // (a background worker with no request culture) can build a localized opening prompt.
        var normalizedCulture = LiveChatSessionProfile.NormalizeCulture(visitorCulture);
        if (!string.IsNullOrWhiteSpace(normalizedCulture))
        {
            chatSession.ExtraProperties[LiveChatConsts.LiveChatVisitorCultureKey] = normalizedCulture;
            chatSession.ExtraProperties[LiveChatHooshvareInvitationContextHelper.VisitorLanguageKey] = normalizedCulture;
        }

        if (intake != null && intake.FormRecordId != Guid.Empty)
        {
            var language = LiveChatSessionProfile.NormalizeCulture(intake.Language) ?? normalizedCulture;
            chatSession.SetFormRecordId(intake.FormRecordId);
            chatSession.ExtraProperties[LiveChatHooshvareInvitationContextHelper.IntakeFormRecordIdKey] =
                intake.FormRecordId.ToString("D");
            chatSession.ExtraProperties[LiveChatHooshvareInvitationContextHelper.IntakeAnswersKey] =
                string.IsNullOrWhiteSpace(intake.AnswersJson) ? "{}" : intake.AnswersJson;
            if (!string.IsNullOrWhiteSpace(language))
            {
                chatSession.ExtraProperties[LiveChatConsts.LiveChatVisitorCultureKey] = language;
                chatSession.ExtraProperties[LiveChatHooshvareInvitationContextHelper.VisitorLanguageKey] = language;
            }

            // The record points at this session id before the session row is inserted.
            // There is no foreign key, so a failed session insert leaves only an unlinked record.
            var forms = LazyServiceProvider.LazyGetRequiredService<IFormChatIntakeIntegrationService>();
            await forms.LinkChatSessionAsync(intake.FormRecordId, chatSession.Id);
        }
        else if (intake?.Language is not null)
        {
            var language = LiveChatSessionProfile.NormalizeCulture(intake.Language);
            if (!string.IsNullOrWhiteSpace(language))
            {
                chatSession.ExtraProperties[LiveChatConsts.LiveChatVisitorCultureKey] = language;
                chatSession.ExtraProperties[LiveChatHooshvareInvitationContextHelper.VisitorLanguageKey] = language;
            }
        }

        if (invitationContext != null)
        {
            foreach (var value in LiveChatHooshvareInvitationContextHelper.BuildContextValues(invitationContext))
            {
                chatSession.ExtraProperties[value.Key] = value.Value;
            }

            chatSession.ExtraProperties[LiveChatHooshvareInvitationContextHelper.SessionIdKey] =
                chatSession.Id.ToString("D");

            if (invitationContext.ContactId != Guid.Empty)
            {
                chatSession.AssignContact(invitationContext.ContactId);
            }
        }

        await StampChannelAsync(chatSession, inbox.InboxId, cancellationToken);
        chatSession = await _chatSessionRepository.InsertAsync(chatSession, autoSave: true, cancellationToken: cancellationToken);

        foreach (var identity in LiveChatVisitorParticipantPlan.Create(
                     !isAnonymous,
                     CurrentUser.Id,
                     anonymousVisitorId!))
        {
            await _chatParticipantRepository.InsertAsync(
                new ChatParticipant(
                    GuidGenerator.Create(),
                    CurrentTenant.Id,
                    chatSession.Id,
                    ChatMessageSenderKind.Visitor,
                    Clock.Now,
                    identity.UserId,
                    identity.AnonymousVisitorId,
                    visitorDisplayName),
                autoSave: true,
                cancellationToken: cancellationToken);
        }

        await PublishSessionCreatedAsync(chatSession);
        try
        {
            await _chatRealtimeNotifier.NotifySessionUpdatedAsync(await MapChatSessionAsync(chatSession, cancellationToken));
        }
        catch (Exception exception)
        {
            Logger.LogWarning(
                exception,
                "LiveChat session {SessionId} was created but the realtime update was not delivered.",
                chatSession.Id);
        }

        var profile = new LiveChatSessionProfile(
            GuidGenerator.Create(),
            chatSession.Id,
            inbox.InboxId,
            inbox.ProjectId,
            isAnonymous,
            visitorDisplayName,
            CurrentTenant.Id,
            initialMode: HandoffMode.Waiting);

        profile = await _sessionRepository.InsertAsync(profile, autoSave: true, cancellationToken: cancellationToken);

        if (!forceWaitingHandoff)
        {
            // Dispatch the initial handoff strategy (StartWithAi/Queue/Agent) via the Elsa seam.
            await _handoffOrchestrator.OnSessionCreatedAsync(new LiveChatHandoffContext
            {
                SessionProfileId = profile.Id,
                ChatSessionId = profile.ChatSessionId,
                InboxId = profile.InboxId,
                ProjectId = profile.ProjectId,
                TenantId = profile.TenantId,
                IsAnonymous = profile.IsAnonymous,
                VisitorDisplayName = profile.VisitorDisplayName,
                Inbox = inbox
            }, cancellationToken);

            // Orchestrator may mutate a different instance (e.g. Waiting → Ai); reload for callers.
            profile = await _sessionRepository.GetAsync(profile.Id, cancellationToken: cancellationToken);
        }

        // A new session always changes queue membership (enters Waiting or AI-active);
        // notify operator consoles so their sidebars refresh without polling.
        try
        {
            await _chatRealtimeNotifier.NotifyOperatorQueueChangedAsync();
        }
        catch
        {
            // Realtime is optional; the fallback poll covers this.
        }

        return profile;
    }

    protected virtual async Task StampChannelAsync(ChatSession chatSession, Guid inboxId, CancellationToken cancellationToken)
    {
        var lookup = LazyServiceProvider.LazyGetService<IChannelAccountBindingLookup>();
        if (lookup == null || inboxId == Guid.Empty)
        {
            return;
        }

        var binding = await lookup.FindAsync(ChannelConnectorType.LiveChatInbox, inboxId.ToString("D"), cancellationToken);
        if (binding == null)
        {
            return;
        }

        chatSession.AssignChannel(binding.ChannelId);
        if (binding.QueueId is Guid queueId && queueId != Guid.Empty)
        {
            chatSession.AssignQueue(queueId);
        }
    }

    protected virtual void EnsureUsageAllowed(ChatUsageCheckResult result)
    {
        if (!result.IsAllowed)
        {
            // The LocalizationKey (e.g. "Chat:AnonymousSessionLimitExceeded") is a registered
            // localization resource key, so ABP localizes it into a user-facing message. The raw
            // ReasonCode (e.g. "AnonymousSessionLimitExceeded") is NOT registered, which produced a
            // bare "Exception of type 'BusinessException' was thrown" with no message. Fall back to
            // the generic usage-limit code when the guard did not provide a localization key.
            throw new BusinessException(result.LocalizationKey ?? ChatErrorCodes.UsageLimitExceeded);
        }
    }

    protected virtual async Task<ChatSessionDto> MapChatSessionAsync(
        ChatSession chatSession,
        CancellationToken cancellationToken = default)
    {
        var participants = await _chatParticipantRepository.GetListBySessionAsync(chatSession.Id, cancellationToken);
        return new ChatSessionDto
        {
            Id = chatSession.Id,
            TenantId = chatSession.TenantId,
            Title = chatSession.Title,
            AccessMode = chatSession.AccessMode,
            ConversationKind = chatSession.ConversationKind,
            ChannelOrigin = chatSession.ChannelOrigin,
            ChannelId = chatSession.ChannelId,
            QueueId = chatSession.QueueId,
            Status = chatSession.Status,
            LastMessageTime = chatSession.LastMessageTime,
            CreationTime = chatSession.CreationTime,
            CreatorId = chatSession.CreatorId,
            LastModificationTime = chatSession.LastModificationTime,
            LastModifierId = chatSession.LastModifierId,
            IsDeleted = chatSession.IsDeleted,
            DeleterId = chatSession.DeleterId,
            DeletionTime = chatSession.DeletionTime,
            Participants = participants.Select(participant => new ChatParticipantDto
            {
                Id = participant.Id,
                TenantId = participant.TenantId,
                SessionId = participant.SessionId,
                UserId = participant.UserId,
                AnonymousVisitorId = participant.AnonymousVisitorId,
                ParticipantKind = participant.ParticipantKind,
                DisplayName = participant.DisplayName,
                JoinedAt = participant.JoinedAt,
                LeftAt = participant.LeftAt
            }).ToList()
        };
    }

    protected virtual async Task PublishSessionCreatedAsync(ChatSession chatSession)
    {
        await _distributedEventBus.PublishAsync(new ChatSessionCreatedEto
        {
            Id = GuidGenerator.Create(),
            SessionId = chatSession.Id,
            TenantId = chatSession.TenantId,
            Title = chatSession.Title,
            AccessMode = chatSession.AccessMode,
            ConversationKind = chatSession.ConversationKind,
            ChannelOrigin = chatSession.ChannelOrigin,
            ChannelId = chatSession.ChannelId,
            QueueId = chatSession.QueueId,
            ContactId = chatSession.ContactId,
            CreatedAt = chatSession.CreationTime,
            OccurredAt = chatSession.CreationTime
        });
    }
}
