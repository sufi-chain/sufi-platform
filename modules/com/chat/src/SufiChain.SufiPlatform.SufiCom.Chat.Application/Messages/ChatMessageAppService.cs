using System.Globalization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Logging;
using SufiChain.SufiPlatform.SufiCom.Channels;
using SufiChain.SufiPlatform.SufiCom.Chat.Attachments;
using SufiChain.SufiPlatform.SufiCom.Chat.ETOs;
using SufiChain.SufiPlatform.SufiCom.Chat.Mapping;
using SufiChain.SufiPlatform.SufiCom.Chat.Permissions;
using SufiChain.SufiPlatform.SufiCom.Chat.Realtime;
using SufiChain.SufiPlatform.SufiCom.Chat.Participants;
using SufiChain.SufiPlatform.SufiCom.Chat.Sessions;
using SufiChain.SufiPlatform.SufiCom.Chat.Usage;
using SufiChain.SufiPlatform.Application.Dtos;
using Volo.Abp;
using Volo.Abp.EventBus.Distributed;
using SufiChain.SufiPlatform.SufiCom.Chat.Features;
using SufiChain.SufiPlatform.SufiCom.Chat.Messages;
using SufiChain.SufiPlatform.SufiCom.Chat.Settings;
using SufiChain.SufiPlatform.SufiCom.Chat.AiUsage;
using Volo.Abp.Authorization.Permissions;
using SufiChain.SufiPlatform.Features;
using Volo.Abp.Settings;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Messages;

[Authorize]
public class ChatMessageAppService : ChatAppService, IChatMessageAppService
{
    protected IChatMessageRepository MessageRepository { get; }
    protected IChatSessionRepository SessionRepository { get; }
    protected ChatMessageManager MessageManager { get; }
    protected IChatUsageGuard UsageGuard { get; }
    protected IChatAttachmentValidator AttachmentValidator { get; }
    protected ChatApplicationMapper Mapper { get; }
    protected IDistributedEventBus DistributedEventBus { get; }
    protected IChatRealtimeNotifier RealtimeNotifier { get; }
    protected IPermissionChecker PermissionChecker { get; }
    protected ChatOutboundMessageDispatcher OutboundMessageDispatcher { get; }
    protected IChatParticipantRepository ParticipantRepository { get; }
    protected IChatSessionDtoEnricher SessionDtoEnricher { get; }

    new IFeatureChecker FeatureChecker { get; }
    protected IChatInboxAssistantAccessChecker AssistantAccessChecker { get; }
    protected ChatAssistantReplyWatchdog AssistantReplyWatchdog { get; }
    protected IChatQuestionCardRepository QuestionCardRepository { get; }
    private readonly ILogger<ChatMessageAppService> _logger;

    public ChatMessageAppService(
        IChatMessageRepository messageRepository,
        IChatSessionRepository sessionRepository,
        ChatMessageManager messageManager,
        IChatUsageGuard usageGuard,
        IChatAttachmentValidator attachmentValidator,
        ChatApplicationMapper mapper,
        IDistributedEventBus distributedEventBus,
        IChatRealtimeNotifier realtimeNotifier,
        IPermissionChecker permissionChecker,
        ChatOutboundMessageDispatcher outboundMessageDispatcher,
        IChatParticipantRepository participantRepository,
        IChatSessionDtoEnricher sessionDtoEnricher,
        IFeatureChecker featureChecker,
        IChatInboxAssistantAccessChecker assistantAccessChecker,
        ChatAssistantReplyWatchdog assistantReplyWatchdog,
        IChatQuestionCardRepository questionCardRepository,
        ILogger<ChatMessageAppService> logger)
    {
        MessageRepository = messageRepository;
        SessionRepository = sessionRepository;
        MessageManager = messageManager;
        UsageGuard = usageGuard;
        AttachmentValidator = attachmentValidator;
        Mapper = mapper;
        DistributedEventBus = distributedEventBus;
        RealtimeNotifier = realtimeNotifier;
        PermissionChecker = permissionChecker;
        OutboundMessageDispatcher = outboundMessageDispatcher;
        ParticipantRepository = participantRepository;
        SessionDtoEnricher = sessionDtoEnricher;
        FeatureChecker = featureChecker;
        AssistantAccessChecker = assistantAccessChecker;
        AssistantReplyWatchdog = assistantReplyWatchdog;
        QuestionCardRepository = questionCardRepository;
        _logger = logger;
    }

    [AllowAnonymous]
    public virtual async Task<ChatMessageDto> SendAsync(SendChatMessageInput input)
    {
        if (input.IsInternal)
        {
            await CheckPolicyAsync(ChatPermissions.Messages.SendInternal);
        }

        var session = await SessionRepository.GetAsync(input.SessionId);
        await AssistantAccessChecker.EnsureCanAccessAsync(session);
        await NormalizePublicSenderKindAsync(input);
        StripReservedMessageExtraProperties(input.ExtraProperties);
        EnsureSenderUserIdIsAuthoritative(input);
        if (CurrentUser.IsAuthenticated)
        {
            await EnsureCanAccessSessionAsync(session);
        }

        if (!await CanSendMessageAsync(session, input))
        {
            await EnsureCanSendMessagesAsync();
        }

        var usageResult = await UsageGuard.CheckCanSendMessageAsync(new ChatSendMessageContext
        {
            TenantId = CurrentTenant.Id,
            SessionId = input.SessionId,
            UserId = GetAuthoritativeSenderUserId(input),
            AnonymousVisitorId = input.AnonymousVisitorId,
            AnonymousClientIpHash = input.AnonymousClientIpHash,
            AccessMode = input.AccessMode,
            SenderKind = input.SenderKind
        });

        await EnsureUsageAllowedAsync(input.SessionId, usageResult);

        await ValidateSendContentAsync(input);

        var attachmentValidation = await ValidateAttachmentsAsync(input.SessionId, input.AttachmentFileIds);

        if (attachmentValidation.Count > 0)
        {
            var attachmentResult = await UsageGuard.CheckCanAttachFileAsync(
                input.SessionId,
                attachmentValidation.Count,
                attachmentValidation.TotalBytes,
                input.AccessMode);
            await EnsureUsageAllowedAsync(input.SessionId, attachmentResult);
        }

        var senderUserId = GetAuthoritativeSenderUserId(input);

        if (input.ClientMessageId is Guid clientMessageId && clientMessageId != Guid.Empty)
        {
            input.ExtraProperties[ChatMessageExtraPropertyKeys.ClientMessageId] = clientMessageId.ToString("D");
            var recent = await MessageRepository.GetListBySessionAsync(
                input.SessionId,
                includeInternal: true,
                skipCount: 0,
                maxResultCount: 200);
            var existing = recent.FirstOrDefault(message =>
                ChatClientMessageId.IsRepeat(message.ExtraProperties, clientMessageId));
            if (existing != null)
            {
                return Mapper.ToDto(existing);
            }
        }

        var message = await MessageManager.SendAsync(
            session,
            input.Body,
            input.SenderKind,
            senderUserId,
            input.AnonymousVisitorId,
            input.IsInternal,
            await PermissionChecker.IsGrantedAsync(ChatPermissions.Inbox.Reply),
            input.Metadata,
            input.ExtraProperties,
            input.AttachmentFileIds);

        await UsageGuard.RecordMessageSentAsync(
            message.SessionId,
            message.SenderKind,
            attachmentValidation.Count,
            attachmentValidation.TotalBytes);
        await OutboundMessageDispatcher.TryDispatchAsync(session, message);
        await PublishMessageSentAsync(message, input.ModelConfigurationId, input.ReasoningEffort);
        var messageDto = Mapper.ToDto(message);
        await RealtimeNotifier.NotifyMessageSentAsync(messageDto);
        await RealtimeNotifier.NotifySessionUpdatedAsync(await MapSessionAsync(session));
        await AssistantReplyWatchdog.ArmAsync(session, message);

        return messageDto;
    }

    public virtual async Task<PagedResultDto<ChatMessageDto>> GetListAsync(GetChatMessageListInput input)
    {
        await EnsureCanReadMessagesAsync();
        var session = await SessionRepository.GetAsync(input.SessionId);
        await EnsureCanAccessSessionAsync(session);

        var includeInternal = input.IncludeInternal && await PermissionChecker.IsGrantedAsync(ChatPermissions.Messages.ViewInternal);
        var totalCount = await MessageRepository.GetCountBySessionAsync(input.SessionId, includeInternal);
        var messages = await MessageRepository.GetListBySessionAsync(
            input.SessionId,
            includeInternal,
            input.SkipCount,
            input.MaxResultCount);

        var dtos = messages.Select(Mapper.ToDto).ToList();
        var cards = await QuestionCardRepository.GetListBySessionAsync(input.SessionId);
        var cardsByMessage = cards.ToDictionary(card => card.MessageId);
        foreach (var dto in dtos)
        {
            if (cardsByMessage.TryGetValue(dto.Id, out var card))
            {
                dto.QuestionCard = ChatQuestionCardMapper.ToDto(card);
            }
        }

        return new PagedResultDto<ChatMessageDto>(totalCount, dtos);
    }

    [Authorize(ChatPermissions.Messages.Delete)]
    public virtual async Task DeleteAsync(Guid messageId)
    {
        var message = await MessageRepository.GetAsync(messageId);
        var session = await SessionRepository.GetAsync(message.SessionId);
        await EnsureCanAccessSessionAsync(session);
        await MessageRepository.DeleteAsync(message);
    }

    public virtual async Task ClearSessionMessagesAsync(Guid sessionId)
    {
        _logger.LogInformation("Chat message clear started. SessionId={SessionId}", sessionId);
        var session = await SessionRepository.GetAsync(sessionId);
        _logger.LogDebug(
            "Chat message clear session loaded. SessionId={SessionId} TenantId={TenantId} CreatorId={CreatorId}",
            sessionId,
            session.TenantId,
            session.CreatorId);
        await EnsureCanClearSessionMessagesAsync(session);
        _logger.LogDebug("Chat message clear authorization passed. SessionId={SessionId}", sessionId);

        // Clearing a session is an explicit owner/admin operation. It must remove
        // the complete transcript, including internal/operator notes, even when the
        // caller is not allowed to read those notes.
        const bool includeInternal = true;
        var totalCount = await MessageRepository.GetCountBySessionAsync(sessionId, includeInternal);
        _logger.LogInformation(
            "Chat message clear count loaded. SessionId={SessionId} TotalCount={TotalCount} IncludeInternal={IncludeInternal}",
            sessionId,
            totalCount,
            includeInternal);
        if (totalCount <= 0)
        {
            _logger.LogInformation("Chat message clear completed with no messages. SessionId={SessionId}", sessionId);
            return;
        }

        // Soft-delete in pages so large sessions do not load unbounded sets.
        const int pageSize = 200;
        while (true)
        {
            var batch = await MessageRepository.GetListBySessionAsync(
                sessionId,
                includeInternal,
                skipCount: 0,
                maxResultCount: pageSize);
            if (batch.Count == 0)
            {
                break;
            }

            _logger.LogDebug(
                "Chat message clear deleting batch. SessionId={SessionId} BatchCount={BatchCount}",
                sessionId,
                batch.Count);
            await MessageRepository.DeleteManyAsync(batch, autoSave: true);
        }

        _logger.LogInformation("Chat message clear completed. SessionId={SessionId} RequestedCount={TotalCount}", sessionId, totalCount);
    }

    protected virtual async Task EnsureCanClearSessionMessagesAsync(ChatSession session)
    {
        if (await IsGrantedAnyAsync(
                ChatPermissions.Messages.Delete,
                ChatPermissions.Sessions.Manage,
                ChatPermissions.Inbox.Manage,
                ChatPermissions.Inbox.Admin))
        {
            return;
        }

        if (CurrentUser.Id.HasValue)
        {
            if (session.CreatorId == CurrentUser.Id)
            {
                return;
            }

            if (await ParticipantRepository.IsParticipantAsync(session.Id, userId: CurrentUser.Id))
            {
                return;
            }
        }

        // Falls through to the standard Messages.Delete denial message.
        await CheckPolicyAsync(ChatPermissions.Messages.Delete);
    }

    protected virtual Task<ChatAttachmentValidationResult> ValidateAttachmentsAsync(
        Guid sessionId,
        IReadOnlyList<Guid> attachmentFileIds)
    {
        if (attachmentFileIds.Count == 0)
        {
            return Task.FromResult(new ChatAttachmentValidationResult());
        }

        return AttachmentValidator.ValidateAsync(sessionId, attachmentFileIds);
    }

    protected virtual async Task ValidateSendContentAsync(SendChatMessageInput input)
    {
        var attachmentIds = input.AttachmentFileIds ?? new List<Guid>();
        var metadata = input.Metadata;
        var hasLocation = metadata?.ContentKind == ChatMessageContentKind.Location;
        var hasVoice = metadata?.ContentKind == ChatMessageContentKind.Voice;
        var hasBody = !string.IsNullOrWhiteSpace(input.Body);

        if (!hasBody && attachmentIds.Count == 0 && !hasLocation)
        {
            throw new BusinessException(ChatErrorCodes.MessageContentRequired);
        }

        if (!string.IsNullOrWhiteSpace(input.Body) && input.Body.Length > ChatConsts.MaxMessageBodyLength)
        {
            throw new BusinessException(ChatErrorCodes.MessageContentRequired);
        }

        if (attachmentIds.Count > 0 || hasVoice)
        {
            if (!await FeatureChecker.IsEnabledAsync(ChatFeatures.Attachments) ||
                !await SettingProvider.IsTrueAsync(ChatSettingNames.General.EnableFileAttachments))
            {
                throw new BusinessException(ChatErrorCodes.AttachmentsDisabled);
            }

            var maxFiles = await SettingProvider.GetAsync<int>(ChatSettingNames.Attachments.MaxFilesPerMessage);
            if (maxFiles <= 0)
            {
                maxFiles = ChatSettingDefaults.MaxFilesPerMessage;
            }

            if (attachmentIds.Count > maxFiles)
            {
                throw new BusinessException(ChatErrorCodes.MaxFilesPerMessageExceeded);
            }
        }

        if (hasVoice &&
            !await SettingProvider.IsTrueAsync(ChatSettingNames.Attachments.EnableVoiceMessages))
        {
            throw new BusinessException(ChatErrorCodes.VoiceMessagesDisabled);
        }

        if (hasLocation)
        {
            if (!await SettingProvider.IsTrueAsync(ChatSettingNames.Attachments.EnableLocationSharing))
            {
                throw new BusinessException(ChatErrorCodes.LocationSharingDisabled);
            }

            if (metadata?.Location == null)
            {
                throw new BusinessException(ChatErrorCodes.MessageContentRequired);
            }
        }
    }

    protected virtual async Task EnsureUsageAllowedAsync(Guid sessionId, ChatUsageCheckResult result)
    {
        if (!result.IsAllowed)
        {
            await RealtimeNotifier.NotifyUsageLimitExceededAsync(sessionId, Mapper.ToDto(result));
            // Use the registered LocalizationKey so ABP renders a localized message; the raw
            // ReasonCode is not a localization key and produced a bare parameterless exception.
            throw new BusinessException(result.LocalizationKey ?? ChatErrorCodes.UsageLimitExceeded);
        }
    }

    protected virtual async Task<bool> CanSendMessageAsync(ChatSession session, SendChatMessageInput input)
    {
        if (await PermissionChecker.IsGrantedAsync(ChatPermissions.Messages.Send) ||
            await PermissionChecker.IsGrantedAsync(ChatPermissions.Inbox.User) ||
            await PermissionChecker.IsGrantedAsync(ChatPermissions.Inbox.Reply))
        {
            return true;
        }

        if (input.SenderKind != ChatMessageSenderKind.Visitor || input.IsInternal)
        {
            return false;
        }

        if (CurrentUser.Id.HasValue)
        {
            return await ParticipantRepository.IsParticipantAsync(session.Id, userId: CurrentUser.Id);
        }

        return !string.IsNullOrWhiteSpace(input.AnonymousVisitorId) &&
               await ParticipantRepository.IsParticipantAsync(
                   session.Id,
                   anonymousVisitorId: input.AnonymousVisitorId);
    }

    protected virtual async Task NormalizePublicSenderKindAsync(SendChatMessageInput input)
    {
        if (input.SenderKind is ChatMessageSenderKind.Assistant or ChatMessageSenderKind.System)
        {
            throw new BusinessException(ChatErrorCodes.InvalidParticipant);
        }

        if (!await PermissionChecker.IsGrantedAsync(ChatPermissions.Inbox.Reply))
        {
            input.SenderKind = ChatMessageSenderKind.Visitor;
        }
    }

    protected virtual void StripReservedMessageExtraProperties(Volo.Abp.Data.ExtraPropertyDictionary extraProperties)
    {
        foreach (var key in extraProperties.Keys.Where(ChatMessageExtraPropertyKeys.IsReserved).ToList())
        {
            extraProperties.Remove(key);
        }
    }

    protected virtual void EnsureSenderUserIdIsAuthoritative(SendChatMessageInput input)
    {
        if (!CurrentUser.IsAuthenticated ||
            input.SenderKind is ChatMessageSenderKind.Assistant or ChatMessageSenderKind.System)
        {
            return;
        }

        if (input.SenderUserId.HasValue && input.SenderUserId != CurrentUser.Id)
        {
            throw new BusinessException(ChatErrorCodes.InvalidParticipant);
        }
    }

    protected virtual Guid? GetAuthoritativeSenderUserId(SendChatMessageInput input)
    {
        if (input.SenderKind is ChatMessageSenderKind.Assistant or ChatMessageSenderKind.System)
        {
            return input.SenderUserId;
        }

        return CurrentUser.IsAuthenticated
            ? CurrentUser.Id
            : input.SenderUserId;
    }

    protected virtual async Task<ChatSessionDto> MapSessionAsync(ChatSession session)
    {
        var participants = await ParticipantRepository.GetListBySessionAsync(session.Id);
        return await SessionDtoEnricher.EnrichAsync(session, participants);
    }

    protected virtual async Task PublishMessageSentAsync(ChatMessage message, Guid? modelConfigurationId = null, string? reasoningEffort = null)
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
            OccurredAt = message.CreationTime,
            ModelConfigurationId = modelConfigurationId,
            ReasoningEffort = reasoningEffort,
            UiCulture = CultureInfo.CurrentUICulture.Name
        };

        await DistributedEventBus.PublishAsync(eto);
    }
}
