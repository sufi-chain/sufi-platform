using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using SufiChain.SufiPlatform.SufiCom.Channels;
using SufiChain.SufiPlatform.SufiCom.Chat.AiUsage;
using SufiChain.SufiPlatform.SufiCom.Chat.ETOs;
using SufiChain.SufiPlatform.SufiCom.Chat.Mapping;
using SufiChain.SufiPlatform.SufiCom.Chat.Participants;
using SufiChain.SufiPlatform.SufiCom.Chat.Permissions;
using SufiChain.SufiPlatform.SufiCom.Chat.Realtime;
using SufiChain.SufiPlatform.SufiCom.Chat.Sessions;
using SufiChain.SufiPlatform.SufiCom.Chat.Usage;
using Volo.Abp;
using Volo.Abp.Authorization;
using Volo.Abp.Data;
using Volo.Abp.Authorization.Permissions;
using Volo.Abp.DependencyInjection;
using Volo.Abp.EventBus.Distributed;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Uow;
using Volo.Abp.Users;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Messages;

/// <summary>
/// In-process store for an assistant transcript. <see cref="ChatPermissions.Messages.Send"/> does not grant it.
/// Each post-commit effect is recorded on its message. A retry of the same operation finishes the effects
/// that did not complete and does not repeat the ones that did.
/// </summary>
public class ChatAssistantTranscriptWriter : IChatAssistantTranscriptWriter, ITransientDependency
{
    private readonly IChatSessionRepository _sessionRepository;
    private readonly IChatMessageRepository _messageRepository;
    private readonly IChatParticipantRepository _participantRepository;
    private readonly IPermissionChecker _permissionChecker;
    private readonly ICurrentUser _currentUser;
    private readonly ICurrentTenant _currentTenant;
    private readonly IUnitOfWorkManager _unitOfWorkManager;
    private readonly ChatMessageManager _messageManager;
    private readonly IChatUsageGuard _usageGuard;
    private readonly ChatOutboundMessageDispatcher _outboundMessageDispatcher;
    private readonly IDistributedEventBus _distributedEventBus;
    private readonly ChatApplicationMapper _mapper;
    private readonly IChatRealtimeNotifier _realtimeNotifier;
    private readonly IChatSessionDtoEnricher _sessionDtoEnricher;
    private readonly ChatAssistantReplyWatchdog _assistantReplyWatchdog;
    private readonly IChatInboxAssistantAccessChecker _assistantAccessChecker;
    private readonly ILogger<ChatAssistantTranscriptWriter> _logger;

    public ChatAssistantTranscriptWriter(
        IChatSessionRepository sessionRepository,
        IChatMessageRepository messageRepository,
        IChatParticipantRepository participantRepository,
        IPermissionChecker permissionChecker,
        ICurrentUser currentUser,
        ICurrentTenant currentTenant,
        IUnitOfWorkManager unitOfWorkManager,
        ChatMessageManager messageManager,
        IChatUsageGuard usageGuard,
        ChatOutboundMessageDispatcher outboundMessageDispatcher,
        IDistributedEventBus distributedEventBus,
        ChatApplicationMapper mapper,
        IChatRealtimeNotifier realtimeNotifier,
        IChatSessionDtoEnricher sessionDtoEnricher,
        ChatAssistantReplyWatchdog assistantReplyWatchdog,
        IChatInboxAssistantAccessChecker assistantAccessChecker,
        ILogger<ChatAssistantTranscriptWriter> logger)
    {
        _sessionRepository = sessionRepository;
        _messageRepository = messageRepository;
        _participantRepository = participantRepository;
        _permissionChecker = permissionChecker;
        _currentUser = currentUser;
        _currentTenant = currentTenant;
        _unitOfWorkManager = unitOfWorkManager;
        _messageManager = messageManager;
        _usageGuard = usageGuard;
        _outboundMessageDispatcher = outboundMessageDispatcher;
        _distributedEventBus = distributedEventBus;
        _mapper = mapper;
        _realtimeNotifier = realtimeNotifier;
        _sessionDtoEnricher = sessionDtoEnricher;
        _assistantReplyWatchdog = assistantReplyWatchdog;
        _assistantAccessChecker = assistantAccessChecker;
        _logger = logger;
    }

    public virtual async Task<List<ChatMessageDto>> SaveForCurrentUserAsync(SendAssistantTranscriptInput input)
    {
        if (string.IsNullOrWhiteSpace(input.Body))
        {
            throw new BusinessException(ChatErrorCodes.MessageContentRequired);
        }

        if (input.IsInternal &&
            !await _permissionChecker.IsGrantedAsync(ChatPermissions.Messages.SendInternal))
        {
            throw new AbpAuthorizationException();
        }

        var session = await _sessionRepository.GetAsync(input.SessionId);
        await EnsureCallerMayStoreAsync(session.Id);
        await _assistantAccessChecker.EnsureCanAccessAsync(session);

        var operationId = input.OperationId != Guid.Empty ? input.OperationId : Guid.NewGuid();
        var existing = await _messageManager.FindAssistantTranscriptAsync(operationId);
        IReadOnlyList<ChatMessage> messages;
        if (existing.Count > 0)
        {
            await EnsureStoredTranscriptMatchesAsync(input, existing);
            messages = existing;
        }
        else
        {
            var usageResult = await _usageGuard.CheckCanSendMessageAsync(new ChatSendMessageContext
            {
                TenantId = _currentTenant.Id,
                SessionId = input.SessionId,
                UserId = _currentUser.Id,
                AccessMode = input.AccessMode,
                SenderKind = ChatMessageSenderKind.Assistant
            });
            if (!usageResult.IsAllowed)
            {
                await _realtimeNotifier.NotifyUsageLimitExceededAsync(input.SessionId, _mapper.ToDto(usageResult));
                throw new BusinessException(usageResult.LocalizationKey ?? ChatErrorCodes.UsageLimitExceeded);
            }

            StripReservedMessageExtraProperties(input.ExtraProperties);
            var saved = await _messageManager.SaveAssistantTranscriptAsync(
                input.SessionId,
                input.Body,
                operationId,
                input.ExtraProperties,
                input.IsInternal,
                isAuthorizedOperator: true);
            if (saved.Messages.Count == 0)
            {
                throw new BusinessException(ChatErrorCodes.MessageContentRequired);
            }

            messages = saved.Messages;
            await EnsureStoredTranscriptMatchesAsync(input, messages);
        }

        await DeliverAsync(input, operationId, messages);
        var stored = await _messageManager.FindAssistantTranscriptAsync(operationId);
        return stored.Select(message => _mapper.ToDto(message)).ToList();
    }

    protected virtual async Task EnsureCallerMayStoreAsync(Guid sessionId)
    {
        if (await _permissionChecker.IsGrantedAsync(ChatPermissions.Inbox.Reply))
        {
            return;
        }

        if (_currentUser.Id.HasValue &&
            await _participantRepository.IsParticipantAsync(sessionId, userId: _currentUser.Id))
        {
            return;
        }

        throw new AbpAuthorizationException();
    }

    protected virtual void StripReservedMessageExtraProperties(ExtraPropertyDictionary extraProperties)
    {
        foreach (var key in extraProperties.Keys.Where(ChatMessageExtraPropertyKeys.IsReserved).ToList())
        {
            extraProperties.Remove(key);
        }
    }

    /// <summary>
    /// The operation id is not a global body hash. A stored turn has to be this session,
    /// this visibility, and this request metadata, and the caller has to be allowed to see it.
    /// </summary>
    protected virtual async Task EnsureStoredTranscriptMatchesAsync(
        SendAssistantTranscriptInput input,
        IReadOnlyList<ChatMessage> messages)
    {
        var first = messages.OrderBy(message => message.AssistantPartIndex).FirstOrDefault();
        if (first == null ||
            messages.Any(message => message.SessionId != input.SessionId || message.IsInternal != input.IsInternal) ||
            !RequestMetadataMatches(first, input.ExtraProperties))
        {
            throw new AbpAuthorizationException();
        }

        await EnsureCallerMayStoreAsync(first.SessionId);
        if (first.IsInternal &&
            !await _permissionChecker.IsGrantedAsync(ChatPermissions.Messages.SendInternal))
        {
            throw new AbpAuthorizationException();
        }
    }

    internal static bool RequestMetadataMatches(ChatMessage message, ExtraPropertyDictionary? requested)
    {
        var stored = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var extraProperty in message.ExtraProperties)
        {
            if (extraProperty.Key.StartsWith("chat.assistantEffect.", StringComparison.Ordinal))
            {
                continue;
            }

            stored[extraProperty.Key] = extraProperty.Value?.ToString() ?? string.Empty;
        }

        var wanted = requested ?? new ExtraPropertyDictionary();
        if (stored.Count != wanted.Count)
        {
            return false;
        }

        foreach (var extraProperty in wanted)
        {
            if (!stored.TryGetValue(extraProperty.Key, out var storedValue) ||
                !string.Equals(storedValue, extraProperty.Value?.ToString() ?? string.Empty, StringComparison.Ordinal))
            {
                return false;
            }
        }

        return true;
    }

    protected virtual async Task DeliverAsync(
        SendAssistantTranscriptInput input,
        Guid operationId,
        IReadOnlyList<ChatMessage> messages)
    {
        var ordered = messages.OrderBy(message => message.AssistantPartIndex).ToList();
        foreach (var message in ordered)
        {
            var partIndex = message.AssistantPartIndex;
            await RunUsageEffectAsync(operationId, partIndex);
            await RunEffectAsync(operationId, partIndex, ChatMessageManager.EffectDispatch, async current =>
            {
                var session = await _sessionRepository.GetAsync(current.SessionId);
                await _outboundMessageDispatcher.TryDispatchAsync(session, current);
            });
            await RunEffectAsync(operationId, partIndex, ChatMessageManager.EffectEvent, current =>
                _distributedEventBus.PublishAsync(
                    CreateMessageSentEvent(input, current, operationId, partIndex),
                    onUnitOfWorkComplete: false,
                    useOutbox: true));
            await RunEffectAsync(operationId, partIndex, ChatMessageManager.EffectRealtime, current =>
                _realtimeNotifier.NotifyMessageSentAsync(_mapper.ToDto(current)));
        }

        var lastIndex = ordered[^1].AssistantPartIndex;
        await RunEffectAsync(operationId, lastIndex, ChatMessageManager.EffectSession, async current =>
        {
            var session = await _sessionRepository.GetAsync(current.SessionId);
            var participants = await _participantRepository.GetListBySessionAsync(session.Id);
            await _realtimeNotifier.NotifySessionUpdatedAsync(await _sessionDtoEnricher.EnrichAsync(session, participants));
        });
        await RunEffectAsync(operationId, lastIndex, ChatMessageManager.EffectWatchdog, async current =>
        {
            var session = await _sessionRepository.GetAsync(current.SessionId);
            await _assistantReplyWatchdog.ArmAsync(session, current);
        });
    }

    /// <summary>
    /// The quota increment and the charge row commit in one transaction.
    /// The message marker is written after that. A crash between them retries the marker and does not count again.
    /// </summary>
    protected virtual async Task RunUsageEffectAsync(Guid operationId, int partIndex)
    {
        var current = await RequirePartAsync(operationId, partIndex);
        if (current.IsAssistantEffectDone(ChatMessageManager.EffectUsage))
        {
            return;
        }

        await _usageGuard.RecordAssistantPartOnceAsync(
            operationId,
            partIndex,
            current.SessionId,
            current.SenderKind);
        await OnUsageChargeCommittedAsync(operationId, partIndex);
        await MarkEffectAsync(operationId, partIndex, ChatMessageManager.EffectUsage);
    }

    /// <summary>
    /// Runs after the usage charge has committed and before its message marker commits.
    /// </summary>
    protected virtual Task OnUsageChargeCommittedAsync(Guid operationId, int partIndex)
    {
        return Task.CompletedTask;
    }

    protected virtual async Task MarkEffectAsync(Guid operationId, int partIndex, string effect)
    {
        using var uow = _unitOfWorkManager.Begin(requiresNew: true, isTransactional: true);
        var current = await _messageRepository.GetAsync((await RequirePartAsync(operationId, partIndex)).Id);
        if (!current.IsAssistantEffectDone(effect))
        {
            current.MarkAssistantEffectDone(effect);
            await _messageRepository.UpdateAsync(current, autoSave: true);
        }

        await uow.CompleteAsync();
    }

    protected virtual async Task RunEffectAsync(
        Guid operationId,
        int partIndex,
        string effect,
        Func<ChatMessage, Task> action)
    {
        var current = await RequirePartAsync(operationId, partIndex);
        if (current.IsAssistantEffectDone(effect))
        {
            return;
        }

        try
        {
            await action(current);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(
                ex,
                "Assistant transcript effect {Effect} failed for operation {OperationId} part {PartIndex}.",
                effect,
                operationId,
                partIndex);
            throw;
        }

        await MarkEffectAsync(operationId, partIndex, effect);
    }

    protected virtual async Task<ChatMessage> RequirePartAsync(Guid operationId, int partIndex)
    {
        var messages = await _messageManager.FindAssistantTranscriptAsync(operationId);
        var message = messages.FirstOrDefault(item => item.AssistantPartIndex == partIndex);
        if (message == null)
        {
            throw new AbpException($"Assistant transcript {operationId} part {partIndex} was not stored.");
        }

        return message;
    }

    protected virtual ChatMessageSentEto CreateMessageSentEvent(
        SendAssistantTranscriptInput input,
        ChatMessage message,
        Guid operationId,
        int partIndex)
    {
        return new ChatMessageSentEto
        {
            Id = EventIdFor(operationId, partIndex),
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
            ModelConfigurationId = input.ModelConfigurationId,
            ReasoningEffort = input.ReasoningEffort
        };
    }

    /// <summary>
    /// Same operation and part always publish the same event id, so a recovered publish is the same event.
    /// </summary>
    public static Guid EventIdFor(Guid operationId, int partIndex)
    {
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes($"chat-assistant-transcript:{operationId:N}:{partIndex}"));
        return new Guid(hash.AsSpan(0, 16));
    }
}
