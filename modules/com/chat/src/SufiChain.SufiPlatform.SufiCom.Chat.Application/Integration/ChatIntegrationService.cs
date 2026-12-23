using System.Globalization;
using Microsoft.AspNetCore.Authorization;
using SufiChain.SufiPlatform.Application.Dtos;
using SufiChain.SufiPlatform.Application.Services;
using SufiChain.SufiPlatform.SufiCom.Chat.ETOs;
using SufiChain.SufiPlatform.SufiCom.Chat.Integration;
using SufiChain.SufiPlatform.SufiCom.Chat.Mapping;
using SufiChain.SufiPlatform.SufiCom.Chat.Messages;
using SufiChain.SufiPlatform.SufiCom.Chat.Participants;
using SufiChain.SufiPlatform.SufiCom.Chat.Permissions;
using SufiChain.SufiPlatform.SufiCom.Chat.Realtime;
using SufiChain.SufiPlatform.SufiCom.Chat.Sessions;
using Volo.Abp;
using Volo.Abp.Authorization;
using Volo.Abp.Data;
using Volo.Abp.EventBus.Distributed;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Integration;

/// <summary>
/// Cross-module Chat integration facade over session/message application services.
/// </summary>
public class ChatIntegrationService : SufiApplicationService, IChatIntegrationService
{
    protected IChatSessionAppService SessionAppService { get; }

    protected IChatMessageAppService MessageAppService { get; }

    protected IChatSessionRepository SessionRepository { get; }

    protected IChatMessageRepository MessageRepository { get; }

    protected IChatParticipantRepository ParticipantRepository { get; }

    protected ChatSessionManager SessionManager { get; }

    protected ChatMessageManager MessageManager { get; }

    protected IChatSessionDtoEnricher SessionDtoEnricher { get; }

    protected ChatApplicationMapper Mapper { get; }

    protected IChatRealtimeNotifier RealtimeNotifier { get; }

    protected IDistributedEventBus DistributedEventBus { get; }

    protected IChatAssistantTranscriptWriter TranscriptWriter { get; }

    public ChatIntegrationService(
        IChatSessionAppService sessionAppService,
        IChatMessageAppService messageAppService,
        IChatSessionRepository sessionRepository,
        IChatMessageRepository messageRepository,
        IChatParticipantRepository participantRepository,
        ChatSessionManager sessionManager,
        ChatMessageManager messageManager,
        IChatSessionDtoEnricher sessionDtoEnricher,
        ChatApplicationMapper mapper,
        IChatRealtimeNotifier realtimeNotifier,
        IDistributedEventBus distributedEventBus,
        IChatAssistantTranscriptWriter transcriptWriter)
    {
        SessionAppService = sessionAppService;
        MessageAppService = messageAppService;
        SessionRepository = sessionRepository;
        MessageRepository = messageRepository;
        ParticipantRepository = participantRepository;
        SessionManager = sessionManager;
        MessageManager = messageManager;
        SessionDtoEnricher = sessionDtoEnricher;
        Mapper = mapper;
        RealtimeNotifier = realtimeNotifier;
        DistributedEventBus = distributedEventBus;
        TranscriptWriter = transcriptWriter;
    }

    public virtual Task<ChatSessionDto> CreateSessionAsync(CreateChatSessionInput input)
    {
        return SessionAppService.CreateAsync(input);
    }

    public virtual async Task<ChatSessionDto> CreateOwnedPlaygroundSessionAsync(
        CreateOwnedPlaygroundSessionInput input)
    {
        if (!CurrentUser.Id.HasValue)
        {
            throw new AbpAuthorizationException();
        }

        var session = await SessionManager.CreateAsync(
            input.Title,
            AccessMode.Internal,
            ConversationKind.Assistant,
            ChannelOrigin.Api);
        session.SetAssistantContext(
            workspaceId: null,
            workspaceName: null,
            assistantId: input.AssistantId,
            externalOrchestration: true,
            origin: ChatSessionOrigin.HooshvarePlayground);
        // ABP's audit setter skips CreatorId when the principal has no tenant claim
        // and the session belongs to a tenant. Stamp it explicitly (sufi-chain#531).
        session.AssignCreator(CurrentUser.Id.Value);
        await SessionRepository.InsertAsync(session, autoSave: true);

        await ParticipantRepository.InsertAsync(
            new ChatParticipant(
                GuidGenerator.Create(),
                CurrentTenant.Id,
                session.Id,
                ChatMessageSenderKind.Operator,
                Clock.Now,
                userId: CurrentUser.Id),
            autoSave: true);

        await DistributedEventBus.PublishAsync(new ChatSessionCreatedEto
        {
            Id = GuidGenerator.Create(),
            SessionId = session.Id,
            TenantId = session.TenantId,
            Title = session.Title,
            AccessMode = session.AccessMode,
            ConversationKind = session.ConversationKind,
            ChannelOrigin = session.ChannelOrigin,
            ChannelId = session.ChannelId,
            QueueId = session.QueueId,
            ContactId = session.ContactId,
            CreatedAt = session.CreationTime,
            OccurredAt = session.CreationTime
        });

        var sessionDto = await MapSessionAsync(session);
        await RealtimeNotifier.NotifySessionUpdatedAsync(sessionDto);
        return sessionDto;
    }

    public virtual Task<ChatSessionDto> GetSessionAsync(Guid sessionId)
    {
        return SessionAppService.GetAsync(sessionId);
    }

    public virtual async Task<ChatSessionDto> GetOwnedSessionAsync(Guid sessionId)
    {
        var session = await GetCurrentUserOwnedSessionAsync(sessionId);
        return await MapSessionAsync(session);
    }

    public virtual Task CloseSessionAsync(Guid sessionId, CloseChatSessionInput? input = null)
    {
        return SessionAppService.CloseAsync(sessionId, input);
    }

    public virtual async Task CloseOwnedSessionAsync(Guid sessionId)
    {
        var session = await GetCurrentUserOwnedSessionAsync(sessionId);
        await SessionManager.CloseAsync(session, CurrentUser.Id);
        await DistributedEventBus.PublishAsync(new ChatSessionClosedEto
        {
            Id = GuidGenerator.Create(),
            SessionId = session.Id,
            TenantId = session.TenantId,
            ClosedByUserId = CurrentUser.Id,
            ClosedAt = Clock.Now,
            OccurredAt = Clock.Now
        });
        await RealtimeNotifier.NotifySessionUpdatedAsync(await MapSessionAsync(session));
    }

    public virtual async Task DeleteOwnedSessionAsync(Guid sessionId)
    {
        var session = await GetCurrentUserOwnedSessionAsync(sessionId);
        await SessionRepository.DeleteAsync(session, autoSave: true);
    }

    public virtual async Task<PagedResultDto<ChatSessionListDto>> GetMySessionsAsync(GetMyChatSessionsInput input)
    {
        if (!CurrentUser.Id.HasValue)
        {
            return new PagedResultDto<ChatSessionListDto>(
                0,
                new List<ChatSessionListDto>());
        }

        var sessions = await SessionRepository.GetSessionsOwnedByUserAsync(
            CurrentTenant.Id,
            CurrentUser.Id.Value,
            input.Status,
            input.ConversationKind,
            input.AccessMode,
            input.AssistantId,
            input.Origin,
            input.ExternalOrchestration,
            input.SkipCount,
            input.MaxResultCount);
        var totalCount = await SessionRepository.CountSessionsOwnedByUserAsync(
            CurrentTenant.Id,
            CurrentUser.Id.Value,
            input.Status,
            input.ConversationKind,
            input.AccessMode,
            input.AssistantId,
            input.Origin,
            input.ExternalOrchestration);

        var items = new List<ChatSessionListDto>();
        foreach (var session in sessions)
        {
            var participants = await ParticipantRepository.GetListBySessionAsync(session.Id);
            items.Add(await SessionDtoEnricher.EnrichListItemAsync(session, participants));
        }

        return new PagedResultDto<ChatSessionListDto>(totalCount, items);
    }

    public virtual async Task<ChatSessionDto> UpdateSessionTitleAsync(
        Guid sessionId,
        UpdateChatSessionTitleInput input)
    {
        await SessionAppService.GetAsync(sessionId);
        var session = await SessionRepository.GetAsync(sessionId);
        return await UpdateTitleCoreAsync(session, input.Title);
    }

    public virtual async Task<ChatSessionDto> UpdateOwnedSessionTitleAsync(
        Guid sessionId,
        UpdateChatSessionTitleInput input)
    {
        var session = await GetCurrentUserOwnedSessionAsync(sessionId);
        return await UpdateTitleCoreAsync(session, input.Title);
    }

    /// <summary>
    /// sufi-chain#551: an assistant reply can exceed the 16000-character body column.
    /// Store it as ordered parts. Metadata stays on the first part, which is the id returned here.
    /// Visitor and operator sends keep the column limit on their own inputs.
    /// </summary>
    public virtual async Task<Guid> PostBotMessageAsync(PostBotMessageInput input)
    {
        var stored = await TranscriptWriter.SaveForCurrentUserAsync(new SendAssistantTranscriptInput
        {
            SessionId = input.SessionId,
            Body = input.Body,
            ExtraProperties = input.ExtraProperties,
            AccessMode = input.AccessMode,
            IsInternal = input.IsInternal,
            ModelConfigurationId = input.ModelConfigurationId,
            ReasoningEffort = input.ReasoningEffort,
            OperationId = input.OperationId != Guid.Empty
                ? input.OperationId
                : AssistantTranscriptOperation.Resolve(Guid.Empty, input.TurnId)
        });

        return stored[0].Id;
    }

    public virtual async Task<Guid> PostVisitorMessageAsync(PostVisitorMessageInput input)
    {
        var session = await SessionRepository.GetAsync(input.SessionId);
        var message = await MessageAppService.SendAsync(new SendChatMessageInput
        {
            SessionId = input.SessionId,
            Body = input.Body,
            SenderKind = ChatMessageSenderKind.Visitor,
            AnonymousVisitorId = input.AnonymousVisitorId,
            AccessMode = session.AccessMode,
            Metadata = input.Metadata,
            AttachmentFileIds = input.AttachmentFileIds
        });

        return message.Id;
    }

    public virtual async Task<Guid> PostOperatorMessageAsync(PostOperatorMessageInput input)
    {
        var message = await MessageAppService.SendAsync(new SendChatMessageInput
        {
            SessionId = input.SessionId,
            Body = input.Body,
            SenderKind = ChatMessageSenderKind.Operator,
            SenderUserId = input.SenderUserId,
            ClientMessageId = input.ClientMessageId,
            AccessMode = input.AccessMode,
            IsInternal = input.IsInternal,
            AttachmentFileIds = input.AttachmentFileIds,
            ExtraProperties = input.ExtraProperties
        });

        return message.Id;
    }

    public virtual async Task<Guid> PostOwnedUserMessageAsync(PostOwnedMessageInput input)
    {
        var session = await GetCurrentUserOwnedSessionAsync(input.SessionId);
        return await PostOwnedMessageAsync(
            session,
            input,
            ChatMessageSenderKind.Operator,
            CurrentUser.Id);
    }

    public virtual async Task<Guid> PostOwnedAssistantMessageAsync(PostOwnedMessageInput input)
    {
        var session = await GetCurrentUserOwnedSessionAsync(input.SessionId);
        return await PostOwnedMessageAsync(
            session,
            input,
            ChatMessageSenderKind.Assistant,
            senderUserId: null);
    }

    public virtual Task<PagedResultDto<ChatMessageDto>> GetMessagesAsync(GetChatMessageListInput input)
    {
        return MessageAppService.GetListAsync(input);
    }

    public virtual async Task<PagedResultDto<ChatMessageDto>> GetOwnedMessagesAsync(GetChatMessageListInput input)
    {
        await GetCurrentUserOwnedSessionAsync(input.SessionId);
        var includeInternal = input.IncludeInternal &&
            await AuthorizationService.IsGrantedAsync(ChatPermissions.Messages.ViewInternal);
        var totalCount = await MessageRepository.GetCountBySessionAsync(input.SessionId, includeInternal);
        var messages = await MessageRepository.GetListBySessionAsync(
            input.SessionId,
            includeInternal,
            input.SkipCount,
            input.MaxResultCount);

        return new PagedResultDto<ChatMessageDto>(
            totalCount,
            messages.Select(Mapper.ToDto).ToList());
    }

    protected virtual async Task<ChatSession> GetCurrentUserOwnedSessionAsync(Guid sessionId)
    {
        if (!CurrentUser.Id.HasValue)
        {
            throw new AbpAuthorizationException();
        }

        var session = await SessionRepository.GetAsync(sessionId);
        if (session.CreatorId == CurrentUser.Id)
        {
            return session;
        }

        // ABP skips CreatorId when the principal's tenant and the session tenant differ.
        // The playground still records this user as a participant. That participant may
        // open the session; a different user stays denied.
        if (session.CreatorId == null
            && await ParticipantRepository.IsParticipantAsync(session.Id, CurrentUser.Id))
        {
            session.AssignCreator(CurrentUser.Id.Value);
            await SessionRepository.UpdateAsync(session, autoSave: true);
            return session;
        }

        throw new AbpAuthorizationException();
    }

    protected virtual async Task<ChatSessionDto> UpdateTitleCoreAsync(ChatSession session, string title)
    {
        session.SetTitle(title);
        await SessionRepository.UpdateAsync(session, autoSave: true);
        var sessionDto = await MapSessionAsync(session);
        await RealtimeNotifier.NotifySessionUpdatedAsync(sessionDto);
        return sessionDto;
    }

    protected virtual async Task<Guid> PostOwnedMessageAsync(
        ChatSession session,
        PostOwnedMessageInput input,
        ChatMessageSenderKind senderKind,
        Guid? senderUserId)
    {
        StripReservedMessageExtraProperties(input.ExtraProperties);
        var message = await MessageManager.SendAsync(
            session,
            input.Body,
            senderKind,
            senderUserId,
            isInternal: input.IsInternal,
            isAuthorizedOperator: true,
            extraProperties: input.ExtraProperties);

        var messageDto = Mapper.ToDto(message);
        await DistributedEventBus.PublishAsync(new ChatMessageSentEto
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
            OccurredAt = message.CreationTime,
            UiCulture = CultureInfo.CurrentUICulture.Name
        });
        await RealtimeNotifier.NotifyMessageSentAsync(messageDto);
        await RealtimeNotifier.NotifySessionUpdatedAsync(await MapSessionAsync(session));
        return message.Id;
    }

    protected virtual void StripReservedMessageExtraProperties(ExtraPropertyDictionary extraProperties)
    {
        foreach (var key in extraProperties.Keys.Where(ChatMessageExtraPropertyKeys.IsReserved).ToList())
        {
            extraProperties.Remove(key);
        }
    }

    protected virtual async Task<ChatSessionDto> MapSessionAsync(ChatSession session)
    {
        var participants = await ParticipantRepository.GetListBySessionAsync(session.Id);
        return await SessionDtoEnricher.EnrichAsync(session, participants);
    }
}
