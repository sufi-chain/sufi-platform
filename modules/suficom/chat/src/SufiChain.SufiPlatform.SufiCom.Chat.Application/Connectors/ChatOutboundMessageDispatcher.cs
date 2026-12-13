using SufiChain.SufiPlatform.SufiCom.Channels.Metadata;
using SufiChain.SufiPlatform.SufiCom.Channels.Outbound;
using SufiChain.SufiPlatform.SufiCom.Chat.Messages;
using SufiChain.SufiPlatform.SufiCom.Chat.Sessions;
using Volo.Abp.DependencyInjection;

namespace SufiChain.SufiPlatform.SufiCom.Channels;

public class ChatOutboundMessageDispatcher : ITransientDependency
{
    protected IChannelConnectorRegistry ConnectorRegistry { get; }
    protected IChatSessionRepository SessionRepository { get; }
    protected IChatMessageRepository MessageRepository { get; }

    public ChatOutboundMessageDispatcher(
        IChannelConnectorRegistry connectorRegistry,
        IChatSessionRepository sessionRepository,
        IChatMessageRepository messageRepository)
    {
        ConnectorRegistry = connectorRegistry;
        SessionRepository = sessionRepository;
        MessageRepository = messageRepository;
    }

    public virtual async Task<DispatchOutboundChannelMessageResult> TryDispatchAsync(
        ChatSession session,
        ChatMessage message,
        CancellationToken cancellationToken = default)
    {
        if (message.IsInternal || message.SenderKind != ChatMessageSenderKind.Operator)
        {
            return NotSent("The message is not an operator reply.");
        }

        var connectorMetadata = session.GetConnectorMetadata();
        if (connectorMetadata == null)
        {
            return NotSent("The session has no channel connector.");
        }

        var connector = ConnectorRegistry.Find(connectorMetadata.ConnectorName);
        if (connector == null)
        {
            return NotSent("The channel connector is not registered.");
        }

        // A cold first contact = the session has no operator-sent connector metadata yet (the
        // last external id on the session, if any, was inbound-only). Multi-account channels use
        // this flag to apply per-connection first-contact daily caps.
        var messageConnectorMetadata = message.GetConnectorMetadata();
        var isFirstContact = messageConnectorMetadata == null
            || string.IsNullOrWhiteSpace(messageConnectorMetadata.ExternalMessageId);

        var result = await connector.DispatchOutboundAsync(new DispatchOutboundChannelMessageInput
        {
            SessionId = session.Id,
            MessageId = message.Id,
            Body = message.Body,
            SessionTitle = session.Title,
            ExternalThreadId = connectorMetadata.ExternalThreadId,
            ReplyToExternalMessageId = connectorMetadata.LastExternalMessageId,
            OperatorUserId = message.SenderUserId,
            MessageConnectorMetadata = messageConnectorMetadata,
            SessionConnectorMetadata = connectorMetadata,
            AttachmentFileIds = message.AttachmentFileIds.ToList(),
            IsFirstContact = isFirstContact
        }, cancellationToken);

        if (!result.Succeeded || result.ExternalMessageId.IsNullOrWhiteSpace())
        {
            return result;
        }

        var previousExternalMessageId = connectorMetadata.LastExternalMessageId;

        message.SetConnectorMetadata(new ChannelMessageConnectorMetadata
        {
            ConnectorName = connector.Name,
            ExternalMessageId = result.ExternalMessageId!,
            InReplyToExternalMessageId = previousExternalMessageId
        });

        connectorMetadata.LastExternalMessageId = result.ExternalMessageId;
        connectorMetadata.InReplyToExternalMessageId = previousExternalMessageId;
        session.SetConnectorMetadata(connectorMetadata);

        await MessageRepository.UpdateAsync(message, autoSave: true, cancellationToken: cancellationToken);
        await SessionRepository.UpdateAsync(session, autoSave: true, cancellationToken: cancellationToken);
        return result;
    }

    private static DispatchOutboundChannelMessageResult NotSent(string reason)
    {
        return new DispatchOutboundChannelMessageResult
        {
            Succeeded = false,
            FailureReason = reason
        };
    }
}
