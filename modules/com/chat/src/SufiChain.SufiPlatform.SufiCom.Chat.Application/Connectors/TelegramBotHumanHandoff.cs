using System.Text.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using SufiChain.SufiPlatform.FileManager;
using SufiChain.SufiPlatform.SufiCom.BusinessChannels;
using SufiChain.SufiPlatform.SufiCom.Channels;
using SufiChain.SufiPlatform.SufiCom.Chat;
using SufiChain.SufiPlatform.SufiCom.Channels.Inbound;
using SufiChain.SufiPlatform.SufiCom.Channels.TelegramBot;
using SufiChain.SufiPlatform.SufiCom.Chat.Bot.Runtime;
using SufiChain.SufiPlatform.SufiCom.Chat.Realtime;
using SufiChain.SufiPlatform.SufiCom.Connections;
using SufiChain.SufiPlatform.SufiCom.Features;
using Volo.Abp.Data;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Features;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Security.Encryption;

namespace SufiChain.SufiPlatform.SufiCom.Channels;

/// <summary>
/// Plain human handoff for a channel-owned Telegram bot. ChatBot bindings are not handled here.
/// The bot token is used only for the Bot API call and is not written to the session, the file, or the log.
/// </summary>
public class TelegramBotHumanHandoff : ITelegramBotHumanHandoff, ITransientDependency
{
    private readonly IRepository<TelegramBotConnection, Guid> _connections;
    private readonly IStringEncryptionService _encryption;
    private readonly IDataFilter _dataFilter;
    private readonly ICurrentTenant _currentTenant;
    private readonly IFeatureChecker _features;
    private readonly IChannelAccountBindingLookup _bindings;
    private readonly IChannelInboundMessageIngestor _ingestor;
    private readonly ITelegramBotApiClient _api;
    private readonly IFileStorageIntegrationService _files;
    private readonly IChatRealtimeNotifier _realtime;
    private readonly IOptions<TelegramBotOptions> _options;
    private readonly ILogger<TelegramBotHumanHandoff> _logger;

    public TelegramBotHumanHandoff(
        IRepository<TelegramBotConnection, Guid> connections,
        IStringEncryptionService encryption,
        IDataFilter dataFilter,
        ICurrentTenant currentTenant,
        IFeatureChecker features,
        IChannelAccountBindingLookup bindings,
        IChannelInboundMessageIngestor ingestor,
        ITelegramBotApiClient api,
        IFileStorageIntegrationService files,
        IChatRealtimeNotifier realtime,
        IOptions<TelegramBotOptions> options,
        ILogger<TelegramBotHumanHandoff> logger)
    {
        _connections = connections;
        _encryption = encryption;
        _dataFilter = dataFilter;
        _currentTenant = currentTenant;
        _features = features;
        _bindings = bindings;
        _ingestor = ingestor;
        _api = api;
        _files = files;
        _realtime = realtime;
        _options = options;
        _logger = logger;
    }

    public virtual async Task<TelegramBotHumanHandoffResult> TryAcceptAsync(
        TelegramBotHumanUpdate update,
        CancellationToken cancellationToken = default)
    {
        TelegramBotConnection? connection;
        using (_dataFilter.Disable<IMultiTenant>())
        {
            connection = await _connections.FindAsync(update.ConnectionId, cancellationToken: cancellationToken);
        }

        if (connection == null)
        {
            return new TelegramBotHumanHandoffResult();
        }

        if (!TryReadToken(connection, update.WebhookSecret, out var token))
        {
            return Denied();
        }

        if (!connection.IsEnabled)
        {
            return Denied();
        }

        if (update.TenantId is Guid urlTenant && urlTenant != Guid.Empty && connection.TenantId != urlTenant)
        {
            return Denied();
        }

        using (_currentTenant.Change(connection.TenantId))
        {
            if (!await _features.IsEnabledAsync(SufiComFeatures.Names.TelegramChannel) ||
                !await _features.IsEnabledAsync(SufiComFeatures.Names.Channels))
            {
                return Accepted();
            }

            var binding = await _bindings.FindAsync(
                ChannelConnectorType.TelegramBot,
                connection.Id.ToString("D"),
                cancellationToken);
            if (binding == null)
            {
                return Accepted();
            }

            await AcceptBoundUpdateAsync(connection, token, update.RawJson, cancellationToken);
            return Accepted();
        }
    }

    protected virtual bool TryReadToken(TelegramBotConnection connection, string? presentedSecret, out string token)
    {
        token = string.Empty;
        try
        {
            var packed = _encryption.Decrypt(connection.EncryptedSecrets);
            if (!TelegramBotSecrets.TryUnpack(packed, out var storedToken, out var secret) ||
                string.IsNullOrWhiteSpace(storedToken) ||
                !TelegramBotSecrets.FixedEquals(presentedSecret, secret))
            {
                return false;
            }

            token = storedToken;
            return true;
        }
        catch (Exception)
        {
            _logger.LogWarning("Telegram bot secret could not be read for connection {ConnectionId}.", connection.Id);
            return false;
        }
    }

    protected virtual async Task AcceptBoundUpdateAsync(
        TelegramBotConnection connection,
        string token,
        string rawJson,
        CancellationToken cancellationToken)
    {
        TelegramUpdate update;
        try
        {
            using var document = JsonDocument.Parse(string.IsNullOrWhiteSpace(rawJson) ? "{}" : rawJson);
            update = TelegramUpdateReader.Read(document.RootElement);
        }
        catch (JsonException)
        {
            _logger.LogWarning("Telegram bot update for connection {ConnectionId} was not JSON.", connection.Id);
            return;
        }

        if (!string.IsNullOrWhiteSpace(update.CallbackQueryId))
        {
            await AnswerCallbackAsync(token, update.CallbackQueryId, connection.Id, cancellationToken);
        }

        if (string.IsNullOrWhiteSpace(update.ChatId) ||
            (string.IsNullOrWhiteSpace(update.Text) && update.Files.Count == 0))
        {
            return;
        }

        var attachmentIds = await DownloadAttachmentsAsync(token, update, connection.Id, cancellationToken);
        if (string.IsNullOrWhiteSpace(update.Text) && attachmentIds.Count == 0)
        {
            return;
        }

        var displayName = Trim(update.UserName, ChannelConsts.MaxDisplayNameLength);
        var conversationTitle = IsGroupChat(update.ChatType) && !string.IsNullOrWhiteSpace(update.ChatTitle)
            ? update.ChatTitle
            : (string.IsNullOrWhiteSpace(displayName) ? connection.DisplayName : displayName);
        var result = await _ingestor.IngestAsync(new IngestInboundChannelMessageInput
        {
            ConnectorName = ChannelNames.Telegram,
            ConnectionId = connection.Id,
            ExternalThreadId = BotTelegramThread.Create(connection.Id, update.ChatId),
            ExternalMessageId = string.IsNullOrWhiteSpace(update.MessageId) ? null : update.MessageId,
            Title = Trim(conversationTitle, ChatConsts.MaxTitleLength),
            Body = update.Text ?? string.Empty,
            AccessMode = AccessMode.PublicAnonymous,
            ConversationKind = ConversationKind.Support,
            ExternalParticipantAddress = update.ChatId,
            ExternalParticipantName = displayName,
            AttachmentFileIds = attachmentIds,
            Sender = new ChannelInboundSenderInput
            {
                AnonymousVisitorId = string.IsNullOrWhiteSpace(update.UserId) ? "telegram" : Trim(update.UserId, ChannelConsts.MaxAnonymousVisitorIdLength),
                SenderKind = ChatMessageSenderKind.Visitor,
                DisplayName = displayName
            }
        });

        if (!result.CreatedNewSession)
        {
            return;
        }

        try
        {
            await _realtime.NotifyOperatorQueueChangedAsync();
        }
        catch (Exception)
        {
            _logger.LogWarning("Operator queue refresh failed after Telegram bot session {SessionId}.", result.SessionId);
        }
    }

    protected virtual async Task<List<Guid>> DownloadAttachmentsAsync(
        string token,
        TelegramUpdate update,
        Guid connectionId,
        CancellationToken cancellationToken)
    {
        var ids = new List<Guid>();
        var max = _options.Value.MaxMediaBytes;
        foreach (var file in update.Files)
        {
            if (max > 0 && file.FileSize is long declared && declared > max)
            {
                continue;
            }

            string? path;
            long? remoteSize;
            try
            {
                var raw = await _api.CallAsync(
                    token,
                    "getFile",
                    JsonSerializer.Serialize(new { file_id = file.FileId }),
                    cancellationToken);
                if (!TelegramBotApiClient.TryReadRemoteFile(raw, out path, out remoteSize) ||
                    !TelegramBotApiClient.IsSafeFilePath(path))
                {
                    continue;
                }
            }
            catch (Exception)
            {
                _logger.LogWarning("Telegram bot file lookup failed for connection {ConnectionId}.", connectionId);
                continue;
            }

            if (max > 0 && remoteSize is long size && size > max)
            {
                continue;
            }

            byte[] content;
            try
            {
                content = await _api.DownloadFileAsync(token, path!, cancellationToken);
            }
            catch (Exception)
            {
                _logger.LogWarning("Telegram bot file download failed for connection {ConnectionId}.", connectionId);
                continue;
            }

            if (content.Length == 0 || (max > 0 && content.Length > max))
            {
                continue;
            }

            var uploaded = await _files.UploadAsync(new FileUploadRequest
            {
                FileName = SafeFileName(file),
                MimeType = string.IsNullOrWhiteSpace(file.MimeType) ? "application/octet-stream" : file.MimeType,
                Content = content,
                StructureKey = ChatFileStructureKeys.Attachments,
                EntityType = ChatEntityTypes.Session,
                AutoConfirm = true
            });
            ids.Add(uploaded.Id);
        }

        return ids;
    }

    protected virtual async Task AnswerCallbackAsync(
        string token,
        string callbackQueryId,
        Guid connectionId,
        CancellationToken cancellationToken)
    {
        try
        {
            await _api.CallAsync(
                token,
                "answerCallbackQuery",
                JsonSerializer.Serialize(new { callback_query_id = callbackQueryId }),
                cancellationToken);
        }
        catch (Exception)
        {
            _logger.LogWarning("Telegram bot callback answer failed for connection {ConnectionId}.", connectionId);
        }
    }

    private static string SafeFileName(TelegramInboundFile file)
    {
        var name = string.IsNullOrWhiteSpace(file.FileName) ? (file.IsImage ? "photo.jpg" : "file.bin") : file.FileName.Trim();
        name = name.Replace('\\', '/');
        var slash = name.LastIndexOf('/');
        if (slash >= 0)
        {
            name = name[(slash + 1)..];
        }

        return string.IsNullOrWhiteSpace(name) ? "file.bin" : name;
    }

    private static bool IsGroupChat(string? chatType) =>
        chatType is "group" or "supergroup" or "channel";

    private static string Trim(string? value, int max)
    {
        var text = (value ?? string.Empty).Trim();
        return text.Length <= max ? text : text[..max];
    }

    private static TelegramBotHumanHandoffResult Accepted()
    {
        return new TelegramBotHumanHandoffResult
        {
            Handled = true,
            Found = true,
            Authorized = true
        };
    }

    private static TelegramBotHumanHandoffResult Denied()
    {
        return new TelegramBotHumanHandoffResult
        {
            Handled = true,
            Found = true,
            Authorized = false
        };
    }
}
