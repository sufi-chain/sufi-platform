using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Logging;
using SufiChain.SufiPlatform.SufiCom.Notifications;
using SufiChain.SufiPlatform.SufiCom.BusinessChannels;
using SufiChain.SufiPlatform.SufiCom.Channels;
using SufiChain.SufiPlatform.SufiCom.Channels.Inbound;
using SufiChain.SufiPlatform.SufiCom.Channels.Metadata;
using SufiChain.SufiPlatform.SufiCom.Chat;
using SufiChain.SufiPlatform.SufiCom.Chat.ETOs;
using SufiChain.SufiPlatform.SufiCom.Chat.Mapping;
using SufiChain.SufiPlatform.SufiCom.Chat.Messages;
using SufiChain.SufiPlatform.SufiCom.Chat.Participants;
using SufiChain.SufiPlatform.SufiCom.Chat.Realtime;
using SufiChain.SufiPlatform.SufiCom.Chat.Sessions;
using SufiChain.SufiPlatform.SufiCRM.Contacts.Contacts;
using SufiChain.SufiPlatform.SufiCom.Chat.Usage;
using Volo.Abp;
using Volo.Abp.DependencyInjection;
using Volo.Abp.DistributedLocking;
using Volo.Abp.EventBus.Distributed;
using Volo.Abp.Guids;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Timing;
using Volo.Abp.Uow;

namespace SufiChain.SufiPlatform.SufiCom.Channels;

/// <summary>
/// Ingests inbound connector messages into Chat sessions and messages for the current tenant.
/// Not an application service: it is never exposed over HTTP and does no permission check, so
/// trusted server-side callers with no user (the inbound email worker) can use it (sufi-chain#458).
/// User-facing callers go through <see cref="ChatInboundMessageAppService"/>, which keeps
/// <c>ChatPermissions.Inbox.Manage</c>.
/// </summary>
[ExposeServices(typeof(IChannelInboundMessageIngestor), typeof(ChatInboundMessageIngestor))]
public class ChatInboundMessageIngestor : IChannelInboundMessageIngestor, ITransientDependency
{
    private static readonly TimeSpan InboundIngestLockTimeout = TimeSpan.FromSeconds(30);

    protected IChannelConnectorRegistry ConnectorRegistry { get; }
    protected IChatSessionRepository SessionRepository { get; }
    protected IChatMessageRepository MessageRepository { get; }
    protected IChatParticipantRepository ParticipantRepository { get; }
    protected ChatSessionManager SessionManager { get; }
    protected ChatMessageManager MessageManager { get; }
    protected IChatUsageGuard UsageGuard { get; }
    protected ChatApplicationMapper Mapper { get; }
    protected IDistributedEventBus DistributedEventBus { get; }
    protected IChatRealtimeNotifier RealtimeNotifier { get; }
    protected IAbpDistributedLock DistributedLock { get; }
    protected IUnitOfWorkManager UnitOfWorkManager { get; }
    protected ICurrentTenant CurrentTenant { get; }
    protected IGuidGenerator GuidGenerator { get; }
    protected IClock Clock { get; }
    protected IAbpLazyServiceProvider LazyServiceProvider { get; }

    public ChatInboundMessageIngestor(
        IChannelConnectorRegistry connectorRegistry,
        IChatSessionRepository sessionRepository,
        IChatMessageRepository messageRepository,
        IChatParticipantRepository participantRepository,
        ChatSessionManager sessionManager,
        ChatMessageManager messageManager,
        IChatUsageGuard usageGuard,
        ChatApplicationMapper mapper,
        IDistributedEventBus distributedEventBus,
        IChatRealtimeNotifier realtimeNotifier,
        IAbpDistributedLock distributedLock,
        IUnitOfWorkManager unitOfWorkManager,
        ICurrentTenant currentTenant,
        IGuidGenerator guidGenerator,
        IClock clock,
        IAbpLazyServiceProvider lazyServiceProvider)
    {
        ConnectorRegistry = connectorRegistry;
        SessionRepository = sessionRepository;
        MessageRepository = messageRepository;
        ParticipantRepository = participantRepository;
        SessionManager = sessionManager;
        MessageManager = messageManager;
        UsageGuard = usageGuard;
        Mapper = mapper;
        DistributedEventBus = distributedEventBus;
        RealtimeNotifier = realtimeNotifier;
        DistributedLock = distributedLock;
        UnitOfWorkManager = unitOfWorkManager;
        CurrentTenant = currentTenant;
        GuidGenerator = guidGenerator;
        Clock = clock;
        LazyServiceProvider = lazyServiceProvider;
    }

    public virtual async Task<IngestInboundChannelMessageResult> IngestAsync(IngestInboundChannelMessageInput input)
    {
        var connector = ConnectorRegistry.Find(input.ConnectorName)
            ?? throw new BusinessException(ChatErrorCodes.ConnectorNotRegistered)
                .WithData("ConnectorName", input.ConnectorName);

        if (input.ExternalThreadId.IsNullOrWhiteSpace())
        {
            throw new BusinessException(ChatErrorCodes.ConnectorExternalThreadIdRequired);
        }

        var lockName = BuildInboundIngestLockName(input, connector);
        IAsyncDisposable? lockHandle = null;
        for (var attempt = 1; attempt <= 3 && lockHandle == null; attempt++)
        {
            lockHandle = await DistributedLock.TryAcquireAsync(lockName, InboundIngestLockTimeout);
            if (lockHandle == null)
            {
                Log().LogWarning(
                    "Inbound ingest lock was not acquired. Attempt {Attempt} of 3. Name={LockName}.",
                    attempt,
                    lockName);
            }
        }

        if (lockHandle == null)
        {
            throw new BusinessException(ChatErrorCodes.InboundIngestLockUnavailable);
        }

        await using var _ = lockHandle;

        using var unitOfWork = UnitOfWorkManager.Begin(
            requiresNew: true,
            isTransactional: true);
        var result = await IngestLockedAsync(input, connector);
        await unitOfWork.CompleteAsync();
        return result;
    }

    protected virtual async Task<IngestInboundChannelMessageResult> IngestLockedAsync(
        IngestInboundChannelMessageInput input,
        IChannelConnector connector)
    {
        ChatSession? session;
        if (input.ConnectionId.HasValue && input.ConnectionId.Value != Guid.Empty)
        {
            session = await SessionRepository.FindByConnectorConnectionAndThreadAsync(
                CurrentTenant.Id,
                connector.Name,
                input.ConnectionId.Value,
                input.ExternalThreadId);
        }
        else
        {
            session = await SessionRepository.FindByConnectorExternalThreadAsync(
                CurrentTenant.Id,
                connector.Name,
                input.ExternalThreadId);
        }

        var createdNewSession = session == null;
        if (session == null)
        {
            session = await CreateSessionFromInboundAsync(input, connector);
        }
        else
        {
            var duplicateResult = await FindDuplicateAsync(session, input, connector);
            if (duplicateResult != null)
            {
                return duplicateResult;
            }

            session = await UpdateSessionConnectorMetadataAsync(session, input, connector);
        }

        var messageMetadata = BuildMessageMetadata(input, connector);
        var usageResult = await UsageGuard.CheckCanSendMessageAsync(new ChatSendMessageContext
        {
            TenantId = CurrentTenant.Id,
            SessionId = session.Id,
            UserId = input.Sender.UserId,
            AnonymousVisitorId = input.Sender.AnonymousVisitorId,
            AnonymousClientIpHash = input.AnonymousClientIpHash,
            AccessMode = input.AccessMode,
            SenderKind = input.Sender.SenderKind
        });

        await EnsureUsageAllowedAsync(session.Id, usageResult);

        var message = await MessageManager.SendAsync(
            session,
            input.Body,
            input.Sender.SenderKind,
            input.Sender.UserId,
            input.Sender.AnonymousVisitorId,
            isInternal: false,
            isAuthorizedOperator: true,
            metadata: null,
            attachmentFileIds: input.AttachmentFileIds,
            connectorMetadata: messageMetadata);

        await UsageGuard.RecordMessageSentAsync(message.SessionId, message.SenderKind);
        await PublishMessageSentAsync(message);

        var messageDto = Mapper.ToDto(message);
        await RealtimeNotifier.NotifyMessageSentAsync(messageDto);
        await RealtimeNotifier.NotifySessionUpdatedAsync(Mapper.ToDto(session));

        return new IngestInboundChannelMessageResult
        {
            SessionId = session.Id,
            MessageId = message.Id,
            CreatedNewSession = createdNewSession
        };
    }

    protected virtual async Task<IngestInboundChannelMessageResult?> FindDuplicateAsync(
        ChatSession session,
        IngestInboundChannelMessageInput input,
        IChannelConnector connector)
    {
        if (input.ExternalMessageId.IsNullOrWhiteSpace())
        {
            return null;
        }

        var message = await MessageRepository.FindByConnectorExternalMessageAsync(
            session.Id,
            connector.Name,
            input.ExternalMessageId);
        if (message == null)
        {
            return null;
        }

        return new IngestInboundChannelMessageResult
        {
            SessionId = session.Id,
            MessageId = message.Id,
            CreatedNewSession = false
        };
    }

    protected virtual string BuildInboundIngestLockName(
        IngestInboundChannelMessageInput input,
        IChannelConnector connector)
    {
        var tenantKey = CurrentTenant.Id?.ToString("N") ?? "host";
        var connectionKey = input.ConnectionId is { } connectionId && connectionId != Guid.Empty
            ? connectionId.ToString("N")
            : "none";
        var conversationKey = string.Join(
            '\n',
            connector.Name.ToUpperInvariant(),
            connectionKey,
            input.ExternalThreadId);
        var conversationHash = Convert.ToHexString(
            SHA256.HashData(Encoding.UTF8.GetBytes(conversationKey)));

        return $"SufiCom:Inbound:{tenantKey}:{conversationHash}";
    }

    protected virtual async Task<ChatSession> CreateSessionFromInboundAsync(
        IngestInboundChannelMessageInput input,
        IChannelConnector connector)
    {
        var usageResult = await UsageGuard.CheckCanStartSessionAsync(new ChatStartSessionContext
        {
            TenantId = CurrentTenant.Id,
            UserId = input.Sender.UserId,
            AnonymousVisitorId = input.Sender.AnonymousVisitorId,
            AnonymousClientIpHash = input.AnonymousClientIpHash,
            AccessMode = input.AccessMode,
            ConversationKind = input.ConversationKind ?? connector.DefaultConversationKind,
            ChannelOrigin = connector.ChannelOrigin
        });

        await EnsureUsageAllowedAsync(Guid.Empty, usageResult);

        var sessionMetadata = BuildSessionMetadata(input, connector);
        var session = await SessionManager.CreateAsync(
            input.Title,
            input.AccessMode,
            input.ConversationKind ?? connector.DefaultConversationKind,
            connector.ChannelOrigin,
            sessionMetadata);

        await StampChannelBindingAsync(session, input, connector);
        await LinkSenderContactAsync(session, input, connector);
        await SessionRepository.InsertAsync(session, autoSave: true);
        await EnsureInboundParticipantAsync(session, input.Sender);
        await PublishSessionCreatedAsync(session);
        if (session.ConversationKind == ConversationKind.Email)
        {
            await PublishOperatorEmailNotificationAsync(session, input.ExternalParticipantAddress);
        }

        return session;
    }

    protected virtual async Task<ChatSession> UpdateSessionConnectorMetadataAsync(
        ChatSession session,
        IngestInboundChannelMessageInput input,
        IChannelConnector connector)
    {
        session.SetConnectorMetadata(BuildSessionMetadata(input, connector, session.GetConnectorMetadata()));
        await LinkSenderContactAsync(session, input, connector);
        await SessionRepository.UpdateAsync(session, autoSave: true);
        return session;
    }

    protected virtual async Task LinkSenderContactAsync(
        ChatSession session,
        IngestInboundChannelMessageInput input,
        IChannelConnector connector)
    {
        if (session.ContactId is Guid existing && existing != Guid.Empty)
        {
            return;
        }

        if (!ChannelSenderContactRequests.TryFromInbound(
                connector.Name,
                input.ExternalParticipantAddress,
                input.ExternalParticipantName,
                input.Sender.AnonymousVisitorId,
                input.Sender.DisplayName,
                out var request))
        {
            return;
        }

        var matcher = LazyServiceProvider.LazyGetService<IChannelSenderContactMatcher>();
        var match = matcher == null
            ? null
            : await matcher.MatchOrCreateAsync(new MatchChannelSenderContactInput
            {
                Email = request.Email,
                TelegramUserId = request.TelegramUserId,
                DisplayName = request.DisplayName
            });
        if (match == null || match.Id == Guid.Empty)
        {
            Log().LogInformation(
                "Inbound sender {From} was not linked to a CRM contact. SufiCRM.ChannelSenderMatch may be off. The address stays on the session participant.",
                input.ExternalParticipantAddress);
            return;
        }

        session.AssignContact(match.Id);
    }

    protected virtual async Task EnsureInboundParticipantAsync(ChatSession session, ChannelInboundSenderInput sender)
    {
        if (sender.UserId.HasValue)
        {
            if (!await ParticipantRepository.IsParticipantAsync(session.Id, sender.UserId, null))
            {
                await ParticipantRepository.InsertAsync(new ChatParticipant(
                    GuidGenerator.Create(),
                    CurrentTenant.Id,
                    session.Id,
                    sender.SenderKind,
                    Clock.Now,
                    userId: sender.UserId,
                    displayName: sender.DisplayName), autoSave: true);
            }

            return;
        }

        if (!sender.AnonymousVisitorId.IsNullOrWhiteSpace()
            && !await ParticipantRepository.IsParticipantAsync(session.Id, null, sender.AnonymousVisitorId))
        {
            await ParticipantRepository.InsertAsync(new ChatParticipant(
                GuidGenerator.Create(),
                CurrentTenant.Id,
                session.Id,
                sender.SenderKind,
                Clock.Now,
                anonymousVisitorId: sender.AnonymousVisitorId,
                displayName: sender.DisplayName), autoSave: true);
        }
    }

    protected virtual ChannelSessionConnectorMetadata BuildSessionMetadata(
        IngestInboundChannelMessageInput input,
        IChannelConnector connector,
        ChannelSessionConnectorMetadata? existingMetadata = null)
    {
        var connectorMetadata = new ChannelSessionConnectorMetadata
        {
            ConnectorName = connector.Name,
            ExternalThreadId = input.ExternalThreadId,
            LastExternalMessageId = input.ExternalMessageId,
            InReplyToExternalMessageId = input.InReplyToExternalMessageId,
            ExternalParticipantAddress = input.ExternalParticipantAddress,
            ExternalParticipantName = input.ExternalParticipantName ?? input.Sender.DisplayName,
            ConnectionId = input.ConnectionId
        };

        if (existingMetadata != null)
        {
            if (connectorMetadata.ExternalParticipantAddress.IsNullOrWhiteSpace())
            {
                connectorMetadata.ExternalParticipantAddress = existingMetadata.ExternalParticipantAddress;
            }

            if (connectorMetadata.ExternalParticipantName.IsNullOrWhiteSpace())
            {
                connectorMetadata.ExternalParticipantName = existingMetadata.ExternalParticipantName;
            }
        }

        return connectorMetadata;
    }

    protected virtual ChannelMessageConnectorMetadata? BuildMessageMetadata(
        IngestInboundChannelMessageInput input,
        IChannelConnector connector)
    {
        if (input.ExternalMessageId.IsNullOrWhiteSpace())
        {
            return null;
        }

        return new ChannelMessageConnectorMetadata
        {
            ConnectorName = connector.Name,
            ExternalMessageId = input.ExternalMessageId,
            InReplyToExternalMessageId = input.InReplyToExternalMessageId,
            ConnectionId = input.ConnectionId
        };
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

    protected virtual async Task StampChannelBindingAsync(
        ChatSession session,
        IngestInboundChannelMessageInput input,
        IChannelConnector connector)
    {
        if (!TryMapConnector(connector.Name, out var connectorType))
        {
            return;
        }

        if (input.ConnectionId is not Guid connectionId || connectionId == Guid.Empty)
        {
            if (connectorType == ChannelConnectorType.EmailMailbox)
            {
                await StampSingleEmailMailboxAsync(session, connectorType);
            }

            return;
        }

        var lookup = LazyServiceProvider.LazyGetService<IChannelAccountBindingLookup>();
        if (lookup == null)
        {
            return;
        }

        var binding = await lookup.FindAsync(connectorType, connectionId.ToString("D"));
        if (binding == null)
        {
            return;
        }

        session.AssignChannel(binding.ChannelId);
        if (binding.QueueId is Guid queueId && queueId != Guid.Empty)
        {
            session.AssignQueue(queueId);
        }
    }

    protected virtual bool TryMapConnector(string connectorName, out ChannelConnectorType connectorType)
    {
        if (string.Equals(connectorName, ChannelNames.TelegramUser, StringComparison.Ordinal))
        {
            connectorType = ChannelConnectorType.TelegramUser;
            return true;
        }

        if (string.Equals(connectorName, ChannelNames.Telegram, StringComparison.Ordinal))
        {
            connectorType = ChannelConnectorType.TelegramBot;
            return true;
        }

        if (InboundEmailInboxRouting.IsEmail(connectorName))
        {
            connectorType = ChannelConnectorType.EmailMailbox;
            return true;
        }

        connectorType = default;
        return false;
    }

    protected virtual async Task StampSingleEmailMailboxAsync(ChatSession session, ChannelConnectorType connectorType)
    {
        var lookup = LazyServiceProvider.LazyGetService<IChannelAccountBindingLookup>();
        var binding = lookup == null ? null : await lookup.FindSingleEnabledAsync(connectorType);
        if (binding == null)
        {
            Log().LogInformation(
                "Inbound email session {SessionId} has no single enabled Email mailbox binding, so it stays unrouted.",
                session.Id);
            return;
        }

        session.AssignChannel(binding.ChannelId);
        if (binding.QueueId is Guid queueId && queueId != Guid.Empty)
        {
            session.AssignQueue(queueId);
        }
    }

    protected virtual async Task PublishOperatorEmailNotificationAsync(ChatSession session, string? from)
    {
        var recipients = LazyServiceProvider.LazyGetService<ChatOperatorInboxRecipients>();
        var users = recipients == null
            ? Array.Empty<Guid>()
            : await recipients.GetAsync();
        if (users.Count == 0)
        {
            Log().LogInformation(
                "Inbound email session {SessionId} has no user granted {Permission}. The notification is still published.",
                session.Id,
                SufiChain.SufiPlatform.SufiCom.Chat.Permissions.ChatPermissions.Inbox.Operator);
        }

        await PublishWithInboxRetryAsync(InboundEmailInboxRouting.CreateNotification(
            session.Id,
            session.Title,
            from,
            users));
    }

    protected virtual async Task PublishWithInboxRetryAsync<TEvent>(TEvent eto)
        where TEvent : class
    {
        for (var attempt = 1; attempt <= 3; attempt++)
        {
            try
            {
                await DistributedEventBus.PublishAsync(eto);
                return;
            }
            catch (Exception exception) when (attempt < 3 && InboundEmailInboxRouting.IsInboxLockFailure(exception))
            {
                Log().LogWarning(
                    exception,
                    "AbpInbox_Default lock was not acquired. Retry {Attempt} of 3.",
                    attempt);
            }
        }
    }

    protected virtual ILogger Log() =>
        LazyServiceProvider.LazyGetService<ILogger<ChatInboundMessageIngestor>>()
        ?? Microsoft.Extensions.Logging.Abstractions.NullLogger<ChatInboundMessageIngestor>.Instance;

    protected virtual async Task PublishSessionCreatedAsync(ChatSession session)
    {
        await PublishWithInboxRetryAsync(new ChatSessionCreatedEto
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
    }

    protected virtual async Task PublishMessageSentAsync(ChatMessage message)
    {
        await PublishWithInboxRetryAsync(new ChatMessageSentEto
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
    }
}
