using SufiChain.SufiPlatform.SufiCom.Channels.Metadata;
using SufiChain.SufiPlatform.SufiCom.Channels.Outbound;
using SufiChain.SufiPlatform.SufiCom.Connections;
using SufiChain.SufiPlatform.FileManager;
using Volo.Abp.DependencyInjection;

namespace SufiChain.SufiPlatform.SufiCom.Channels.Telegram;

/// <summary>
/// Bidirectional chat connector for Telegram user-account conversations (MTProto / TDLib).
/// Outbound dispatch is forwarded to the ForeignHost through <see cref="ITelegramForeignGateway"/>.
/// Inbound ingest is delivered by the ForeignHost via the dedicated bridge controller.
/// </summary>
public class TelegramUserChannelConnector : IChannelConnector, ITransientDependency
{
    protected ITelegramConnectionRepository ConnectionRepository { get; }
    protected ITelegramForeignGateway Gateway { get; }

    protected ITelegramRateLimiter RateLimiter { get; }

    public TelegramUserChannelConnector(
        ITelegramConnectionRepository connectionRepository,
        ITelegramForeignGateway gateway,
        IFileStorageIntegrationService fileStorage,
        ITelegramRateLimiter rateLimiter)
    {
        ConnectionRepository = connectionRepository;
        Gateway = gateway;
        FileStorage = fileStorage;
        RateLimiter = rateLimiter;
    }

    protected IFileStorageIntegrationService FileStorage { get; }

    public string Name => ChannelNames.TelegramUser;

    public ChannelOrigin ChannelOrigin => ChannelOrigin.TelegramUser;

    public ConversationKind DefaultConversationKind => ConversationKind.Support;

    public virtual async Task<DispatchOutboundChannelMessageResult> DispatchOutboundAsync(
        DispatchOutboundChannelMessageInput input,
        CancellationToken cancellationToken = default)
    {
        var connectionId = input.SessionConnectorMetadata.ConnectionId;
        if (!connectionId.HasValue || connectionId.Value == Guid.Empty)
        {
            return Failure("Telegram user session is missing the connection id.");
        }

        var connection = await ConnectionRepository.FindAsync(connectionId.Value, cancellationToken: cancellationToken);
        if (connection == null)
        {
            return Failure("Telegram connection was not found.");
        }

        if (!connection.CanSend())
        {
            return Failure($"Telegram connection is not ready to send (state={connection.AuthState}, enabled={connection.IsEnabled}).");
        }

        // Per-connection Iran-side throttle (Phase 5). Enforced before the foreign gateway call;
        // on denial we surface the reason + retry-after so the dispatcher can report it.
        var rateDecision = await RateLimiter.CheckAsync(
            connection,
            input.SessionConnectorMetadata.ExternalThreadId,
            input.IsFirstContact,
            cancellationToken);

        if (!rateDecision.Allowed)
        {
            return Failure(rateDecision.Reason ?? "Telegram rate limited.", rateDecision.RetryAfterSeconds);
        }

        var result = await Gateway.SendOutboundAsync(new SendTelegramOutboundRequest
        {
            MessageId = input.MessageId,
            ConnectionId = connection.Id,
            ExternalThreadId = input.SessionConnectorMetadata.ExternalThreadId,
            Body = input.Body,
            ReplyToExternalMessageId = input.ReplyToExternalMessageId,
            Attachments = await ResolveAttachmentsAsync(input.AttachmentFileIds, cancellationToken)
        }, cancellationToken);

        if (!result.Succeeded || string.IsNullOrWhiteSpace(result.ExternalMessageId))
        {
            // FloodWait surfaced by the foreign gateway short-circuit: expose the remaining window.
            int? retryAfter = null;
            if (result.FloodWaitUntil.HasValue)
            {
                var seconds = (int)Math.Ceiling((result.FloodWaitUntil.Value - DateTime.UtcNow).TotalSeconds);
                retryAfter = seconds > 0 ? seconds : null;
            }
            return Failure(result.FailureReason ?? "Telegram foreign gateway rejected the outbound message.", retryAfter);
        }

        return new DispatchOutboundChannelMessageResult
        {
            Succeeded = true,
            ExternalMessageId = result.ExternalMessageId
        };
    }

    /// <summary>
    /// Resolves Chat FileManager file ids into outbound media references carrying a short-lived
    /// Iran-issued access token. The ForeignHost pulls bytes from the Iran FileManager using the
    /// token; no byte payloads cross the gateway.
    /// </summary>
    protected virtual async Task<List<TelegramOutboundAttachment>> ResolveAttachmentsAsync(
        List<Guid> fileIds,
        CancellationToken cancellationToken)
    {
        if (fileIds == null || fileIds.Count == 0)
        {
            return new List<TelegramOutboundAttachment>();
        }

        var attachments = new List<TelegramOutboundAttachment>(fileIds.Count);
        foreach (var fileId in fileIds)
        {
            if (fileId == Guid.Empty)
            {
                continue;
            }

            var reference = await FileStorage.GetAsync(fileId);
            var accessToken = await FileStorage.GetAccessTokenAsync(fileId);
            attachments.Add(new TelegramOutboundAttachment
            {
                FileId = reference.Id,
                FileName = reference.FileName,
                MimeType = reference.MimeType,
                Size = reference.SizeInBytes,
                AccessToken = accessToken
            });
        }

        return attachments;
    }

    private static DispatchOutboundChannelMessageResult Failure(string reason)
    {
        return new DispatchOutboundChannelMessageResult
        {
            Succeeded = false,
            FailureReason = reason
        };
    }

    private static DispatchOutboundChannelMessageResult Failure(string reason, int? retryAfterSeconds)
        => new() { Succeeded = false, FailureReason = reason, RetryAfterSeconds = retryAfterSeconds };
}
