using SufiChain.SufiPlatform.Application.Services;
using SufiChain.SufiPlatform.SufiWorks.LiveChat.Repositories;
using SufiChain.SufiPlatform.SufiCom;
using SufiChain.SufiPlatform.SufiCom.Channels;
using SufiChain.SufiPlatform.SufiCom.Chat;
using SufiChain.SufiPlatform.SufiCom.Chat.ConversationLinks;
using SufiChain.SufiPlatform.SufiCom.Chat.ETOs;
using SufiChain.SufiPlatform.SufiCom.Chat.Mapping;
using SufiChain.SufiPlatform.SufiCom.Chat.Messages;
using SufiChain.SufiPlatform.SufiCom.Chat.Participants;
using SufiChain.SufiPlatform.SufiCom.Chat.Realtime;
using SufiChain.SufiPlatform.SufiCom.Chat.Sessions;
using SufiChain.SufiPlatform.SufiCom.Chat.Transcripts;
using SufiChain.SufiPlatform.SufiCom.Chat.Usage;
using Volo.Abp;
using Volo.Abp.DependencyInjection;
using Volo.Abp.EventBus.Distributed;
using Volo.Abp.Uow;

namespace SufiChain.SufiPlatform.SufiWorks.LiveChat.Integration;

/// <summary>
/// Default Chat integration. Writes messages/transcripts/links through Chat services only —
/// LiveChat stores no message content. Stamps <c>FirstResponseAt</c> on the first
/// operator/AI reply via the session profile (unitOfWork-scoped).
/// </summary>
public class LiveChatChatIntegration : SufiApplicationService, ILiveChatChatIntegration, ITransientDependency
{
    private readonly ChatMessageManager _messageManager;
    private readonly ChatSessionManager _sessionManager;
    private readonly IChatSessionRepository _chatSessionRepository;
    private readonly IChatParticipantRepository _chatParticipantRepository;
    private readonly IChatMessageRepository _chatMessageRepository;
    private readonly IConversationLinkRepository _conversationLinkRepository;
    private readonly IConversationLinkAppService _conversationLinkAppService;
    private readonly ILiveChatSessionProfileRepository _sessionRepository;
    private readonly ChatApplicationMapper _mapper;
    private readonly ChatOutboundMessageDispatcher _outboundMessageDispatcher;
    private readonly IChatRealtimeNotifier _realtimeNotifier;
    private readonly IDistributedEventBus _distributedEventBus;
    private readonly IChatUsageGuard _chatUsageGuard;

    public LiveChatChatIntegration(
        ChatMessageManager messageManager,
        ChatSessionManager sessionManager,
        IChatSessionRepository chatSessionRepository,
        IChatParticipantRepository chatParticipantRepository,
        IChatMessageRepository chatMessageRepository,
        IConversationLinkRepository conversationLinkRepository,
        IConversationLinkAppService conversationLinkAppService,
        ILiveChatSessionProfileRepository sessionRepository,
        ChatApplicationMapper mapper,
        ChatOutboundMessageDispatcher outboundMessageDispatcher,
        IChatRealtimeNotifier realtimeNotifier,
        IDistributedEventBus distributedEventBus,
        IChatUsageGuard chatUsageGuard)
    {
        _messageManager = messageManager;
        _sessionManager = sessionManager;
        _chatSessionRepository = chatSessionRepository;
        _chatParticipantRepository = chatParticipantRepository;
        _chatMessageRepository = chatMessageRepository;
        _conversationLinkRepository = conversationLinkRepository;
        _conversationLinkAppService = conversationLinkAppService;
        _sessionRepository = sessionRepository;
        _mapper = mapper;
        _outboundMessageDispatcher = outboundMessageDispatcher;
        _realtimeNotifier = realtimeNotifier;
        _distributedEventBus = distributedEventBus;
        _chatUsageGuard = chatUsageGuard;
    }

    public virtual async Task<ChatMessageDto> SendOperatorReplyAsync(
        Guid chatSessionId,
        Guid operatorUserId,
        string body,
        Guid? sessionProfileId = null,
        IReadOnlyCollection<Guid>? attachmentFileIds = null,
        ChatMessageMetadataModel? metadata = null,
        bool isInternal = false,
        CancellationToken cancellationToken = default)
    {
        var session = await _chatSessionRepository.GetAsync(chatSessionId, cancellationToken: cancellationToken);
        var message = await _messageManager.SendAsync(
            session,
            body,
            ChatMessageSenderKind.Operator,
            operatorUserId,
            isInternal: isInternal,
            metadata: metadata,
            attachmentFileIds: attachmentFileIds,
            isAuthorizedOperator: true);

       if (!isInternal)
       {
           await StampFirstResponseAsync(sessionProfileId, cancellationToken);
           await StampActivityAsync(sessionProfileId, cancellationToken);
       }

       return await CompleteMessageSendAsync(session, message, cancellationToken);
    }

    public virtual async Task<ChatMessageDto> SendAiReplyAsync(
        Guid chatSessionId,
        string body,
        Guid workspaceId,
        CancellationToken cancellationToken = default, Volo.Abp.Data.ExtraPropertyDictionary? sourceMetadata = null)
    {
        var session = await _chatSessionRepository.GetAsync(chatSessionId, cancellationToken: cancellationToken);
        var message = await _messageManager.SendAsync(
            session,
            body,
            ChatMessageSenderKind.Assistant,
            isAuthorizedOperator: true, extraProperties: sourceMetadata);

       await StampFirstResponseAsync(null, cancellationToken);
       await StampActivityAsync(null, cancellationToken);
       return await CompleteMessageSendAsync(session, message, cancellationToken);
    }

    public virtual async Task<ChatMessageDto> SendSystemMessageAsync(Guid chatSessionId, string body, CancellationToken cancellationToken = default)
    {
        var session = await _chatSessionRepository.GetAsync(chatSessionId, cancellationToken: cancellationToken);
        var message = await _messageManager.SendAsync(
            session,
            body,
            ChatMessageSenderKind.System,
            isAuthorizedOperator: true);

        return await CompleteMessageSendAsync(session, message, cancellationToken);
    }

    public virtual async Task<ChatMessageDto> PostVisitorMessageAsync(
        Guid chatSessionId,
        string body,
        string? anonymousVisitorId = null,
        IReadOnlyCollection<Guid>? attachmentFileIds = null,
        ChatMessageMetadataModel? metadata = null,
        Guid? sessionProfileId = null,
        CancellationToken cancellationToken = default)
    {
        var session = await _chatSessionRepository.GetAsync(chatSessionId, cancellationToken: cancellationToken);
        var attachments = attachmentFileIds?.ToList() ?? new List<Guid>();

        var usageResult = await _chatUsageGuard.CheckCanSendMessageAsync(new ChatSendMessageContext
        {
            TenantId = CurrentTenant.Id,
            SessionId = chatSessionId,
            UserId = CurrentUser.Id,
            AnonymousVisitorId = anonymousVisitorId,
            AccessMode = session.AccessMode,
            SenderKind = ChatMessageSenderKind.Visitor
        }, cancellationToken);

        if (!usageResult.IsAllowed)
        {
            throw new BusinessException(usageResult.LocalizationKey ?? ChatErrorCodes.UsageLimitExceeded);
        }

        var message = await _messageManager.SendAsync(
            session,
            body,
            ChatMessageSenderKind.Visitor,
            CurrentUser.Id,
            anonymousVisitorId,
            isAuthorizedOperator: true,
            metadata: metadata,
            attachmentFileIds: attachments);

        await _chatUsageGuard.RecordMessageSentAsync(
            message.SessionId,
            message.SenderKind,
            attachments.Count,
            attachmentBytes: 0,
            cancellationToken);

        await StampActivityAsync(sessionProfileId, cancellationToken);

        return await CompleteMessageSendAsync(session, message, cancellationToken);
    }

    public virtual async Task<ChatTranscriptDto> ExportTranscriptAsync(Guid chatSessionId, bool includeInternal = false, CancellationToken cancellationToken = default)
    {
        var session = await _chatSessionRepository.GetAsync(chatSessionId, cancellationToken: cancellationToken);
        var participants = await _chatParticipantRepository.GetListBySessionAsync(chatSessionId, cancellationToken);
        var messages = await _chatMessageRepository.GetListBySessionAsync(chatSessionId, includeInternal, 0, int.MaxValue, cancellationToken);
        var links = await _conversationLinkRepository.GetListBySessionAsync(chatSessionId, cancellationToken);

        return new ChatTranscriptDto
        {
            Session = _mapper.ToDto(session, participants),
            Messages = messages.Select(_mapper.ToDto).ToList(),
            Links = links.Select(_mapper.ToDto).ToList(),
            ExportedAt = Clock.Now
        };
    }

    public virtual async Task<string> ExportTranscriptAsTextAsync(Guid chatSessionId, bool includeInternal = false, CancellationToken cancellationToken = default)
    {
        var transcript = await ExportTranscriptAsync(chatSessionId, includeInternal, cancellationToken);
        var builder = new System.Text.StringBuilder();
        builder.AppendLine(transcript.Session.Title ?? transcript.Session.Id.ToString("D"));

        foreach (var message in transcript.Messages.OrderBy(message => message.CreationTime))
        {
            builder.AppendLine($"[{message.CreationTime:u}] {message.SenderKind}: {message.Body}");
        }

        return builder.ToString();
    }

    public virtual async Task<ConversationLinkDto> CreateConversationLinkAsync(
        Guid chatSessionId, string linkedEntityType, Guid linkedEntityId, string? linkRole = null, CancellationToken cancellationToken = default)
    {
        return await _conversationLinkAppService.CreateAsync(new CreateConversationLinkInput
        {
            SessionId = chatSessionId,
            LinkedEntityType = linkedEntityType,
            LinkedEntityId = linkedEntityId.ToString(),
            LinkRole = linkRole
        });
    }

    public virtual async Task<List<ConversationLinkDto>> GetSessionLinksAsync(Guid chatSessionId, CancellationToken cancellationToken = default)
    {
        return await _conversationLinkAppService.GetBySessionAsync(chatSessionId);
    }

    public virtual async Task CloseChatSessionAsync(
        Guid chatSessionId,
        Guid? closedByUserId = null,
        CancellationToken cancellationToken = default)
    {
        var session = await _chatSessionRepository.GetAsync(chatSessionId, cancellationToken: cancellationToken);
        if (session.Status == ChatSessionStatus.Closed)
        {
            return;
        }

        await _sessionManager.CloseAsync(session, closedByUserId);
        await PublishSessionClosedAsync(session, closedByUserId);
        await _realtimeNotifier.NotifySessionUpdatedAsync(await MapSessionAsync(session, cancellationToken));
    }

    /// <summary>
    /// Stamps the first operator/AI response time on the LiveChat profile. Idempotent.
    /// Loads by Chat session id when the profile id isn't known to the caller.
    /// </summary>
    [UnitOfWork]
    protected virtual async Task StampFirstResponseAsync(Guid? sessionProfileId, CancellationToken cancellationToken)
    {
        var profile = sessionProfileId is { } id
            ? await _sessionRepository.FindAsync(id, cancellationToken: cancellationToken)
            : null;

        // Caller didn't pass the profile id; first-response stamping for AI replies without
        // a profile reference is a no-op here (the handoff manager already stamps on mode change).
        if (profile is null)
        {
            return;
        }

       if (profile.FirstResponseAt is null)
       {
           profile.RecordFirstResponse(Clock.Now);
           await _sessionRepository.UpdateAsync(profile, cancellationToken: cancellationToken);
       }
   }

    /// <summary>
    /// Stamps <see cref="Sessions.LiveChatSessionProfile.LastActivityAt"/> on the LiveChat
    /// profile so the idle-sweep worker keeps an open session alive while messages flow.
    /// Mirrors <see cref="StampFirstResponseAsync"/>: loads by profile id when known and is
    /// a no-op when the caller (AI reply) has no profile reference (the handoff manager
    /// already stamps activity on mode change). Best-effort for AI replies without a profile.
    /// </summary>
    [UnitOfWork]
    protected virtual async Task StampActivityAsync(Guid? sessionProfileId, CancellationToken cancellationToken)
    {
        if (sessionProfileId is not { } id)
        {
            return;
        }

        var profile = await _sessionRepository.FindAsync(id, cancellationToken: cancellationToken);
        if (profile is null || profile.IsClosed)
        {
            return;
        }

        profile.RecordActivity(Clock.Now);
        await _sessionRepository.UpdateAsync(profile, cancellationToken: cancellationToken);
    }

    protected virtual async Task<ChatMessageDto> CompleteMessageSendAsync(
        ChatSession session,
        ChatMessage message,
        CancellationToken cancellationToken)
    {
        await _outboundMessageDispatcher.TryDispatchAsync(session, message, cancellationToken);
        await PublishMessageSentAsync(message);

        var messageDto = _mapper.ToDto(message);

        // sufi-chain#548: an internal note is never broadcast. The notifier routes internal messages to the
        // operator-only group, but refusing here as well means no future notifier change can push a note to
        // the visitor circuit, which joins the same session group. Operators keep their own note locally.
        if (!message.IsInternal)
        {
            await _realtimeNotifier.NotifyMessageSentAsync(messageDto);
        }

        await _realtimeNotifier.NotifySessionUpdatedAsync(await MapSessionAsync(session, cancellationToken));

        return messageDto;
    }

    protected virtual async Task<ChatSessionDto> MapSessionAsync(ChatSession session, CancellationToken cancellationToken)
    {
        var participants = await _chatParticipantRepository.GetListBySessionAsync(session.Id, cancellationToken);
        return _mapper.ToDto(session, participants);
    }

    protected virtual async Task PublishSessionClosedAsync(ChatSession session, Guid? closedByUserId)
    {
        var eto = new ChatSessionClosedEto
        {
            Id = GuidGenerator.Create(),
            SessionId = session.Id,
            TenantId = session.TenantId,
            ClosedByUserId = closedByUserId,
            ClosedAt = Clock.Now,
            OccurredAt = Clock.Now
        };

        await _distributedEventBus.PublishAsync(eto);
    }

    protected virtual async Task PublishMessageSentAsync(ChatMessage message)
    {
        var eto = new ChatMessageSentEto
        {
            Id = GuidGenerator.Create(),
            MessageId = message.Id,
            TenantId = message.TenantId,
            SessionId = message.SessionId,
            SenderKind = message.SenderKind,
            SenderUserId = message.SenderUserId,
            AnonymousVisitorId = message.AnonymousVisitorId,
            IsInternal = message.IsInternal,
            AttachmentFileIds = message.AttachmentFileIds.ToList(),
            SentAt = message.CreationTime,
            OccurredAt = message.CreationTime
        };

        await _distributedEventBus.PublishAsync(eto);
    }
}
