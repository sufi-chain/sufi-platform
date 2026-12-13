using System.Text.Json;
using SufiChain.SufiPlatform.FileManager;
using SufiChain.SufiPlatform.SufiCom.Channels.Outbound;
using SufiChain.SufiPlatform.SufiCom.Chat.Bot.Runtime;
using Volo.Abp.DependencyInjection;

namespace SufiChain.SufiPlatform.SufiCom.Channels.TelegramBot;

/// <summary>
/// Telegram Bot API connector. This is not <c>TelegramUserChannelConnector</c>.
/// </summary>
public class TelegramBotChannelConnector : IChannelConnector, ITransientDependency
{
    public const int MaxTextLength = 4000;

    protected ITelegramBotApiClient Api { get; }
    protected IBotTelegramCredentialReader Credentials { get; }
    protected ITelegramBotConnectionCredentialSource ChannelCredentials { get; }
    protected IFileStorageIntegrationService FileStorage { get; }

    public TelegramBotChannelConnector(
        ITelegramBotApiClient api,
        IBotTelegramCredentialReader credentials,
        ITelegramBotConnectionCredentialSource channelCredentials,
        IFileStorageIntegrationService fileStorage)
    {
        Api = api;
        Credentials = credentials;
        ChannelCredentials = channelCredentials;
        FileStorage = fileStorage;
    }

    public string Name => ChannelNames.Telegram;

    public ChannelOrigin ChannelOrigin => ChannelOrigin.Telegram;

    public ConversationKind DefaultConversationKind => ConversationKind.Support;

    public virtual async Task<DispatchOutboundChannelMessageResult> DispatchOutboundAsync(
        DispatchOutboundChannelMessageInput input,
        CancellationToken cancellationToken = default)
    {
        if (!BotTelegramThread.TryReadBindingId(input.SessionConnectorMetadata.ExternalThreadId, out var bindingId) ||
            !BotTelegramThread.TryReadChatId(input.SessionConnectorMetadata.ExternalThreadId, out var chatId))
        {
            return Failure("Telegram bot session is missing the external thread id.");
        }

        var credential = await FindCredentialAsync(bindingId, cancellationToken);
        if (credential == null || string.IsNullOrWhiteSpace(credential.BotToken))
        {
            return Failure("Telegram bot token was not found for this binding.");
        }

        string? externalMessageId = null;
        if (!string.IsNullOrWhiteSpace(input.Body))
        {
            foreach (var part in Split(input.Body))
            {
                var json = JsonSerializer.Serialize(new
                {
                    chat_id = chatId,
                    text = part
                });
                var raw = await Api.CallAsync(credential.BotToken, "sendMessage", json, cancellationToken);
                externalMessageId = ReadMessageId(raw) ?? externalMessageId;
                if (externalMessageId == null && !IsOk(raw))
                {
                    return Failure("Telegram Bot API rejected the outbound message.");
                }
            }
        }

        foreach (var fileId in input.AttachmentFileIds ?? new List<Guid>())
        {
            if (fileId == Guid.Empty)
            {
                continue;
            }

            var file = await FileStorage.GetContentAsync(fileId);
            var call = TelegramBotApiClient.MediaCall(file.MimeType, image: false);
            var raw = await Api.SendFileAsync(
                credential.BotToken,
                call.Method,
                chatId,
                call.Field,
                file.FileName,
                file.MimeType,
                file.Content,
                cancellationToken);
            externalMessageId = ReadMessageId(raw) ?? externalMessageId;
            if (externalMessageId == null && !IsOk(raw))
            {
                return Failure("Telegram Bot API rejected the outbound file.");
            }
        }

        if (externalMessageId == null)
        {
            return Failure("Telegram bot outbound message was empty.");
        }

        return new DispatchOutboundChannelMessageResult
        {
            Succeeded = true,
            ExternalMessageId = externalMessageId ?? Guid.NewGuid().ToString("N")
        };
    }

    public static IEnumerable<string> Split(string? body)
    {
        var text = body ?? string.Empty;
        if (text.Length <= MaxTextLength)
        {
            yield return text;
            yield break;
        }

        for (var index = 0; index < text.Length; index += MaxTextLength)
        {
            var length = Math.Min(MaxTextLength, text.Length - index);
            yield return text.Substring(index, length);
        }
    }

    public static string? ReadMessageId(string raw)
    {
        try
        {
            using var document = JsonDocument.Parse(string.IsNullOrWhiteSpace(raw) ? "{}" : raw);
            if (document.RootElement.TryGetProperty("result", out var result) &&
                result.TryGetProperty("message_id", out var id))
            {
                return id.ToString();
            }
        }
        catch (JsonException)
        {
            return null;
        }

        return null;
    }

    public static bool IsOk(string raw)
    {
        try
        {
            using var document = JsonDocument.Parse(string.IsNullOrWhiteSpace(raw) ? "{}" : raw);
            return document.RootElement.TryGetProperty("ok", out var ok) && ok.ValueKind == JsonValueKind.True;
        }
        catch (JsonException)
        {
            return false;
        }
    }

    protected virtual async Task<BotTelegramCredential?> FindCredentialAsync(Guid bindingId, CancellationToken cancellationToken)
    {
        var channel = await ChannelCredentials.FindAsync(bindingId, cancellationToken);
        if (channel != null && !string.IsNullOrWhiteSpace(channel.BotToken))
        {
            return channel;
        }

        return await Credentials.FindAsync(bindingId, cancellationToken);
    }

    protected virtual DispatchOutboundChannelMessageResult Failure(string reason)
    {
        return new DispatchOutboundChannelMessageResult
        {
            Succeeded = false,
            FailureReason = reason
        };
    }
}
