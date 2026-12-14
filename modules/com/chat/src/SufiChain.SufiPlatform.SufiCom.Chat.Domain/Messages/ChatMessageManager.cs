using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using SufiChain.SufiPlatform.SufiCom.Channels.Metadata;
using SufiChain.SufiPlatform.SufiCom.Chat.Events;
using SufiChain.SufiPlatform.SufiCom.Chat.Participants;
using SufiChain.SufiPlatform.SufiCom.Chat.Sessions;
using Volo.Abp;
using Volo.Abp.Data;
using Volo.Abp.Domain.Services;
using Volo.Abp.Uow;
namespace SufiChain.SufiPlatform.SufiCom.Chat.Messages;

public class ChatMessageManager : DomainService
{
    public const string EffectUsage = "usage";
    public const string EffectDispatch = "dispatch";
    public const string EffectEvent = "event";
    public const string EffectRealtime = "realtime";
    public const string EffectSession = "session";
    public const string EffectWatchdog = "watchdog";

    private readonly IChatMessageRepository _messageRepository;
    private readonly IChatParticipantRepository _participantRepository;
    private readonly IChatSessionRepository _sessionRepository;

    public ChatMessageManager(
        IChatMessageRepository messageRepository,
        IChatParticipantRepository participantRepository,
        IChatSessionRepository sessionRepository)
    {
        _messageRepository = messageRepository;
        _participantRepository = participantRepository;
        _sessionRepository = sessionRepository;
    }

    public virtual async Task<ChatMessage> SendAsync(
        ChatSession session,
        string body,
        ChatMessageSenderKind senderKind,
        Guid? senderUserId = null,
        string? anonymousVisitorId = null,
        bool isInternal = false,
        bool isAuthorizedOperator = false,
        ChatMessageMetadataModel? metadata = null,
        ExtraPropertyDictionary? extraProperties = null,
        IEnumerable<Guid>? attachmentFileIds = null,
        ChannelMessageConnectorMetadata? connectorMetadata = null,
        bool preserveBodyEdges = false,
        bool autoSave = true,
        Guid? assistantOperationId = null,
        int assistantPartIndex = 0)
    {
        session.EnsureOpen();

        if (!isAuthorizedOperator && !await _participantRepository.IsParticipantAsync(
                session.Id,
                senderUserId,
                anonymousVisitorId))
        {
            throw new BusinessException(ChatErrorCodes.ParticipantRequired);
        }

        var attachmentList = attachmentFileIds?.ToList() ?? new List<Guid>();
        var hasLocation = metadata?.ContentKind == ChatMessageContentKind.Location;
        var bodyMissing = preserveBodyEdges
            ? string.IsNullOrEmpty(body)
            : string.IsNullOrWhiteSpace(body);
        if (bodyMissing && attachmentList.Count == 0 && !hasLocation)
        {
            throw new BusinessException(ChatErrorCodes.MessageContentRequired);
        }

        var message = new ChatMessage(
            GuidGenerator.Create(),
            CurrentTenant.Id,
            session.Id,
            body,
            senderKind,
            senderUserId,
            anonymousVisitorId,
            isInternal,
            metadata,
            attachmentList,
            preserveBodyEdges);
        if (assistantOperationId.HasValue)
        {
            message.AssignAssistantOperation(assistantOperationId.Value, assistantPartIndex);
        }

        if (extraProperties != null)
        {
            foreach (var extraProperty in extraProperties)
            {
                message.ExtraProperties[extraProperty.Key] = extraProperty.Value;
            }
        }
        message.SetConnectorMetadata(connectorMetadata);

        await _messageRepository.InsertAsync(message, autoSave: autoSave);

        session.MarkMessageReceived(message.Id, Clock.Now);
        await _sessionRepository.UpdateAsync(session, autoSave: autoSave);

        return message;
    }

    /// <summary>
    /// Stores an assistant reply that may be longer than the body column.
    /// Every part is written in one transaction. A later failure rolls the earlier parts back.
    /// Parts of a split reply keep their edges, including a whitespace-only tail.
    /// A reply that is only whitespace is not stored.
    /// <paramref name="operationId"/> is the turn. A retry of that turn returns the committed parts.
    /// The same text in another turn uses another id and is stored again.
    /// <paramref name="isAuthorizedOperator"/> is not implied. Callers that already proved
    /// they may write this session pass <c>true</c>. Other callers fail the participant check.
    /// </summary>
    public virtual async Task<AssistantTranscriptSaveResult> SaveAssistantTranscriptAsync(
        Guid sessionId,
        string body,
        Guid operationId,
        ExtraPropertyDictionary? firstPartExtraProperties = null,
        bool isInternal = false,
        bool isAuthorizedOperator = false)
    {
        if (string.IsNullOrWhiteSpace(body))
        {
            return new AssistantTranscriptSaveResult(Array.Empty<ChatMessage>(), alreadyStored: true);
        }

        if (operationId == Guid.Empty)
        {
            throw new AbpException("An assistant transcript operation id is required.");
        }

        var parts = ChatMessageBodySplitter.Split(body);
        var preserveBodyEdges = parts.Count > 1;
        var unitOfWorkManager = LazyServiceProvider.LazyGetRequiredService<IUnitOfWorkManager>();

        try
        {
            using var uow = unitOfWorkManager.Begin(requiresNew: true, isTransactional: true);
            if (isAuthorizedOperator)
            {
                var existing = await FindAssistantTranscriptAsync(operationId);
                if (existing.Count > 0)
                {
                    return new AssistantTranscriptSaveResult(existing, alreadyStored: true);
                }
            }

            var session = await _sessionRepository.GetAsync(sessionId);
            var created = new List<ChatMessage>(parts.Count);
            for (var index = 0; index < parts.Count; index++)
            {
                var extras = new ExtraPropertyDictionary();
                if (index == 0 && firstPartExtraProperties != null)
                {
                    foreach (var extraProperty in firstPartExtraProperties)
                    {
                        extras[extraProperty.Key] = extraProperty.Value;
                    }
                }

                created.Add(await SendAsync(
                    session,
                    parts[index],
                    ChatMessageSenderKind.Assistant,
                    senderUserId: null,
                    anonymousVisitorId: null,
                    isInternal: isInternal,
                    isAuthorizedOperator: isAuthorizedOperator,
                    metadata: null,
                    extraProperties: extras.Count > 0 ? extras : null,
                    attachmentFileIds: null,
                    connectorMetadata: null,
                    preserveBodyEdges: preserveBodyEdges,
                    autoSave: true,
                    assistantOperationId: operationId,
                    assistantPartIndex: index));
            }

            await uow.CompleteAsync();
            return new AssistantTranscriptSaveResult(created, alreadyStored: false);
        }
        catch (Exception ex) when (IsAssistantOperationConflict(ex))
        {
            // The unique index rejects the loser. The winner may not be visible to the
            // first lookup after the failed insert, so read it again before giving up.
            for (var attempt = 0; attempt < 5; attempt++)
            {
                var winner = await FindAssistantTranscriptAsync(operationId);
                if (winner.Count > 0)
                {
                    return new AssistantTranscriptSaveResult(winner, alreadyStored: true);
                }
            }

            throw;
        }
    }

    public virtual async Task<IReadOnlyList<ChatMessage>> FindAssistantTranscriptAsync(Guid operationId)
    {
        if (operationId == Guid.Empty)
        {
            return Array.Empty<ChatMessage>();
        }

        return await _messageRepository.GetListByAssistantOperationAsync(operationId);
    }

    private static bool IsAssistantOperationConflict(Exception exception)
    {
        for (var current = exception; current != null; current = current.InnerException)
        {
            if (current.Message.Contains("UNIQUE", StringComparison.OrdinalIgnoreCase) ||
                current.Message.Contains("duplicate key", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }
}

public sealed class AssistantTranscriptSaveResult
{
    public AssistantTranscriptSaveResult(IReadOnlyList<ChatMessage> messages, bool alreadyStored)
    {
        Messages = messages;
        AlreadyStored = alreadyStored;
    }

    public IReadOnlyList<ChatMessage> Messages { get; }

    public bool AlreadyStored { get; }
}
