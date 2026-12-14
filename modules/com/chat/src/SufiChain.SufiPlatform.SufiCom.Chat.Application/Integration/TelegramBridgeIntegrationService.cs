using Microsoft.Extensions.Logging;
using SufiChain.SufiPlatform.Application.Services;
using SufiChain.SufiPlatform.SufiCom.Channels;
using SufiChain.SufiPlatform.SufiCom.Channels.Inbound;
using SufiChain.SufiPlatform.SufiCom;
using SufiChain.SufiPlatform.SufiCom.Chat;
using SufiChain.SufiPlatform.SufiCom.Connections;
using SufiChain.SufiPlatform.FileManager;
using SufiChain.SufiPlatform.SufiCom.Localization;
using Volo.Abp;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Uow;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Integration;

/// <summary>
/// Iran-side M2M integration service exposed to the ForeignHost Telegram runtime.
/// Resolves tenant context from the referenced TelegramConnection and delegates inbound
/// messages to <see cref="IChannelInboundMessageIngestor"/> (ConnectionId session axis)
/// and auth-state callbacks to the <see cref="TelegramConnection"/> aggregate.
/// </summary>
public class TelegramBridgeIntegrationService : SufiApplicationService, ITelegramBridgeIntegrationService
{
    protected ITelegramConnectionRepository ConnectionRepository { get; }

    // Ingestor, not IChannelInboundMessageAppService: the bridge runs with no user (HMAC-only,
    // anonymous M2M), and the app service requires ChatPermissions.Inbox.Manage
    // (AbpAuthorizationException, sufi-chain#458).
    protected IChannelInboundMessageIngestor InboundMessageIngestor { get; }

    new ICurrentTenant CurrentTenant { get; }
    new ILogger<TelegramBridgeIntegrationService> Logger { get; }

    public TelegramBridgeIntegrationService(
        ITelegramConnectionRepository connectionRepository,
        IChannelInboundMessageIngestor inboundMessageIngestor,
        IFileStorageIntegrationService fileStorage,
        ICurrentTenant currentTenant,
        ILogger<TelegramBridgeIntegrationService> logger)
    {
        ConnectionRepository = connectionRepository;
        InboundMessageIngestor = inboundMessageIngestor;
        FileStorage = fileStorage;
        CurrentTenant = currentTenant;
        Logger = logger;
        LocalizationResource = typeof(SufiComResource);
    }

    protected IFileStorageIntegrationService FileStorage { get; }

    [UnitOfWork]
    public virtual async Task<IngestTelegramBridgeResult> IngestAsync(IngestTelegramBridgeInput input)
    {
        var connection = await ResolveConnectionAsync(input.ConnectionId, input.ForeignSessionKey);
        using var _ = CurrentTenant.Change(connection.TenantId);

        var attachmentFileIds = await ResolveInboundAttachmentsAsync(input.Attachments);

        var ingest = new IngestInboundChannelMessageInput
        {
            ConnectorName = ChannelNames.TelegramUser,
            ExternalThreadId = input.ExternalThreadId,
            ExternalMessageId = input.ExternalMessageId,
            InReplyToExternalMessageId = input.InReplyToExternalMessageId,
            ConnectionId = connection.Id,
            Body = input.Body,
            AccessMode = AccessMode.PublicAnonymous,
            ConversationKind = ConversationKind.Support,
            Title = TrimTitle(string.IsNullOrWhiteSpace(input.Title) ? input.ParticipantName : input.Title),
            ExternalParticipantAddress = input.ParticipantAddress,
            ExternalParticipantName = input.ParticipantName,
            Sender = new ChannelInboundSenderInput
            {
                AnonymousVisitorId = input.AnonymousVisitorId,
                DisplayName = input.ParticipantName,
                SenderKind = ChatMessageSenderKind.Visitor
            },
            AttachmentFileIds = attachmentFileIds
        };

        var result = await InboundMessageIngestor.IngestAsync(ingest);

        Logger.LogInformation(
            "Telegram bridge ingested message {MessageId} into session {SessionId} (new={Created}, connection={ConnectionId}, thread={Thread})",
            result.MessageId, result.SessionId, result.CreatedNewSession, connection.Id, input.ExternalThreadId);

        return new IngestTelegramBridgeResult
        {
            SessionId = result.SessionId,
            MessageId = result.MessageId,
            CreatedNewSession = result.CreatedNewSession
        };
    }

    [UnitOfWork]
    public virtual async Task UpdateStatusAsync(UpdateTelegramBridgeStatusInput input)
    {
        var connection = await ResolveConnectionAsync(input.ConnectionId, input.ForeignSessionKey);
        using var _ = CurrentTenant.Change(connection.TenantId);

        if (!Enum.TryParse<TelegramAuthState>(input.AuthState, ignoreCase: true, out var state))
        {
            throw new BusinessException(SufiComDomainErrorCodes.TelegramGatewayUnavailable)
                .WithData("Reason", $"Unknown Telegram auth state '{input.AuthState}'.");
        }

        switch (state)
        {
            case TelegramAuthState.Ready:
                connection.MarkReady();
                break;
            case TelegramAuthState.WaitPhone:
                if (!string.IsNullOrWhiteSpace(input.ForeignSessionKey))
                {
                    connection.PrepareForAuth(input.ForeignSessionKey);
                }
                break;
            case TelegramAuthState.WaitCode:
                connection.MarkWaitCode();
                break;
            case TelegramAuthState.WaitPassword:
                connection.MarkWaitPassword();
                break;
            case TelegramAuthState.Disconnected:
                connection.MarkDisconnected();
                break;
            case TelegramAuthState.Error:
                connection.MarkError(input.ErrorCode, input.FloodWaitUntil, input.SpamRestricted);
                break;
        }

        await ConnectionRepository.UpdateAsync(connection, autoSave: true);

        Logger.LogInformation(
            "Telegram bridge status update connection={ConnectionId} state={State} floodUntil={Flood} spam={Spam}",
            connection.Id, state, input.FloodWaitUntil, input.SpamRestricted);
    }

    /// <summary>
    /// Resolves inbound Telegram media into Chat FileManager file ids. When the ForeignHost
    /// delivers base64 bytes (<see cref="TelegramInboundAttachment.ContentBase64"/>) the file is
    /// uploaded through the shared FileManager integration service; otherwise only the external
    /// reference is logged (the real TDLib binding downloads bytes from Telegram during the ops
    /// hardening step) and the attachment is skipped so the stub loop stays deterministic.
    /// </summary>
    protected virtual async Task<List<Guid>> ResolveInboundAttachmentsAsync(List<TelegramInboundAttachment>? attachments)
    {
        var fileIds = new List<Guid>();
        if (attachments == null || attachments.Count == 0)
        {
            return fileIds;
        }

        foreach (var attachment in attachments)
        {
            if (string.IsNullOrWhiteSpace(attachment.ContentBase64))
            {
                Logger.LogInformation(
                    "Telegram bridge skipping inbound attachment without bytes (externalFileId={ExternalFileId}, name={FileName})",
                    attachment.ExternalFileId, attachment.FileName);
                continue;
            }

            byte[] content;
            try
            {
                content = Convert.FromBase64String(attachment.ContentBase64);
            }
            catch (FormatException ex)
            {
                Logger.LogWarning(ex,
                    "Telegram bridge received malformed attachment bytes (externalFileId={ExternalFileId}); skipping",
                    attachment.ExternalFileId);
                continue;
            }

            var uploaded = await FileStorage.UploadAsync(new FileUploadRequest
            {
                FileName = string.IsNullOrWhiteSpace(attachment.FileName)
                    ? $"telegram-{(attachment.ExternalFileId.IsNullOrWhiteSpace() ? Guid.NewGuid().ToString("N") : attachment.ExternalFileId)}"
                    : attachment.FileName,
                MimeType = string.IsNullOrWhiteSpace(attachment.MimeType) ? "application/octet-stream" : attachment.MimeType,
                Content = content,
                StructureKey = ChatFileStructureKeys.Attachments,
                EntityType = ChatEntityTypes.Session,
                AutoConfirm = true
            });

            fileIds.Add(uploaded.Id);
        }

        return fileIds;
    }

    protected virtual async Task<TelegramConnection> ResolveConnectionAsync(Guid connectionId, string? foreignSessionKey)
    {
        TelegramConnection? connection = null;

        if (connectionId != Guid.Empty)
        {
            connection = await ConnectionRepository.FindAsync(connectionId);
        }

        if (connection == null && !string.IsNullOrWhiteSpace(foreignSessionKey))
        {
            connection = await ConnectionRepository.FindByForeignSessionKeyAsync(foreignSessionKey);
        }

        if (connection == null)
        {
            throw new BusinessException(SufiComDomainErrorCodes.TelegramConnectionNotFound)
                .WithData("ConnectionId", connectionId);
        }

        return connection;
    }

    private static string? TrimTitle(string? value)
    {
        var text = (value ?? string.Empty).Trim();
        if (text.Length == 0)
        {
            return null;
        }

        return text.Length <= ChatConsts.MaxTitleLength ? text : text[..ChatConsts.MaxTitleLength];
    }
}
