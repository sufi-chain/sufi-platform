using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Options;
using SufiChain.SufiPlatform.SufiCom.Connections;
using SufiChain.SufiPlatform.SufiCom.Outbound;
using Volo.Abp.DependencyInjection;

namespace SufiChain.SufiPlatform.SufiCom.Channels.TelegramBot;

public class TelegramBotApiClient : ITelegramBotApiClient, ITransientDependency
{
    public const string TokenHeader = "X-Telegram-Bot-Token";

    public const string MethodHeader = "X-Telegram-Bot-Method";

    public const string ChatHeader = "X-Telegram-Bot-Chat-Id";

    public const string FileNameHeader = "X-Telegram-Bot-File-Name";

    public const string MimeHeader = "X-Telegram-Bot-Mime-Type";

    public const string ApiBaseHeader = "X-Telegram-Api-Base";

    protected IHttpClientFactory HttpClientFactory { get; }
    protected IOptions<TelegramBotOptions> Options { get; }
    protected IForeignHostOutboundTransport Transport { get; }

    public TelegramBotApiClient(
        IHttpClientFactory httpClientFactory,
        IOptions<TelegramBotOptions> options,
        IForeignHostOutboundTransport transport)
    {
        HttpClientFactory = httpClientFactory;
        Options = options;
        Transport = transport;
    }

    public virtual async Task<string> CallAsync(
        string botToken,
        string method,
        string jsonBody,
        CancellationToken cancellationToken = default)
    {
        var options = Options.Value;
        var decision = Transport.Current;
        var client = HttpClientFactory.CreateClient(TelegramBotOptions.HttpClientName);
        using var request = new HttpRequestMessage(HttpMethod.Post, ResolveRequestUri(options, decision, botToken, method));
        request.Content = new StringContent(jsonBody ?? "{}", Encoding.UTF8, "application/json");
        if (decision.BotRelay)
        {
            request.Headers.TryAddWithoutValidation(TokenHeader, botToken);
            request.Content = new StringContent(JsonSerializer.Serialize(new TelegramBotRelayBody
            {
                Method = method,
                ApiBaseUrl = options.ApiBaseUrl,
                Payload = ParsePayload(jsonBody)
            }), Encoding.UTF8, "application/json");
            await SignAsync(request, decision.SharedKey, cancellationToken);
        }

        using var response = await client.SendAsync(request, cancellationToken);
        return await response.Content.ReadAsStringAsync(cancellationToken);
    }

    public virtual async Task<string> SendFileAsync(
        string botToken,
        string method,
        string chatId,
        string fileField,
        string fileName,
        string mimeType,
        byte[] content,
        CancellationToken cancellationToken = default)
    {
        var options = Options.Value;
        var decision = Transport.Current;
        var client = HttpClientFactory.CreateClient(TelegramBotOptions.HttpClientName);
        using var request = new HttpRequestMessage(HttpMethod.Post, ResolveFileUri(options, decision, botToken, method, upload: true));
        if (decision.BotRelay)
        {
            request.Headers.TryAddWithoutValidation(TokenHeader, botToken);
            request.Headers.TryAddWithoutValidation(MethodHeader, method);
            request.Headers.TryAddWithoutValidation(ChatHeader, chatId);
            request.Headers.TryAddWithoutValidation(FileNameHeader, fileName);
            request.Headers.TryAddWithoutValidation(MimeHeader, string.IsNullOrWhiteSpace(mimeType) ? "application/octet-stream" : mimeType);
            request.Headers.TryAddWithoutValidation(ApiBaseHeader, string.IsNullOrWhiteSpace(options.ApiBaseUrl) ? "https://api.telegram.org" : options.ApiBaseUrl);
            request.Content = new ByteArrayContent(content ?? Array.Empty<byte>());
            request.Content.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");
            await SignAsync(request, decision.SharedKey, cancellationToken);
        }
        else
        {
            var form = new MultipartFormDataContent();
            form.Add(new StringContent(chatId), "chat_id");
            var file = new ByteArrayContent(content ?? Array.Empty<byte>());
            file.Headers.ContentType = new MediaTypeHeaderValue(string.IsNullOrWhiteSpace(mimeType) ? "application/octet-stream" : mimeType);
            form.Add(file, fileField, string.IsNullOrWhiteSpace(fileName) ? "file" : fileName);
            request.Content = form;
        }

        using var response = await client.SendAsync(request, cancellationToken);
        return await response.Content.ReadAsStringAsync(cancellationToken);
    }

    public virtual async Task<byte[]> DownloadFileAsync(string botToken, string filePath, CancellationToken cancellationToken = default)
    {
        if (!IsSafeFilePath(filePath))
        {
            return Array.Empty<byte>();
        }

        var options = Options.Value;
        var decision = Transport.Current;
        var client = HttpClientFactory.CreateClient(TelegramBotOptions.HttpClientName);
        using var request = new HttpRequestMessage(HttpMethod.Post, ResolveFileUri(options, decision, botToken, method: null, upload: false));
        if (decision.BotRelay)
        {
            var json = JsonSerializer.Serialize(new FileDownloadBody
            {
                ApiBaseUrl = options.ApiBaseUrl,
                FilePath = filePath
            });
            request.Headers.TryAddWithoutValidation(TokenHeader, botToken);
            request.Content = new StringContent(json, Encoding.UTF8, "application/json");
            await SignAsync(request, decision.SharedKey, cancellationToken);
        }
        else
        {
            request.Method = HttpMethod.Get;
            request.RequestUri = BuildFileUri(options.ApiBaseUrl, botToken, filePath);
            request.Content = null;
        }

        using var response = await client.SendAsync(request, cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            return Array.Empty<byte>();
        }

        return await response.Content.ReadAsByteArrayAsync(cancellationToken);
    }

    public static Uri BuildUri(TelegramBotOptions options, string botToken, string method)
    {
        if (!string.IsNullOrWhiteSpace(options.RelayBaseUrl))
        {
            return new Uri(new Uri(options.RelayBaseUrl.TrimEnd('/') + "/"), "api/telegram-bot/relay");
        }

        var root = string.IsNullOrWhiteSpace(options.ApiBaseUrl)
            ? "https://api.telegram.org"
            : options.ApiBaseUrl.TrimEnd('/');
        return new Uri($"{root}/bot{botToken}/{method}");
    }

    /// <summary>
    /// Applies the shared outbound decision. <see cref="BuildUri"/> stays a pure function of the
    /// options object so existing callers can still show a relay URL. <see cref="CallAsync"/> uses
    /// this method. The Bot API stays direct unless <c>ForeignHost:Enabled</c> is true and a
    /// relay URL was selected. A filled <c>TelegramBot:RelayBaseUrl</c> does not turn the relay on.
    /// </summary>
    public static Uri ResolveRequestUri(
        TelegramBotOptions options,
        ForeignHostOutboundDecision decision,
        string botToken,
        string method)
    {
        if (decision.BotRelay && !string.IsNullOrWhiteSpace(decision.BotBaseUrl))
        {
            return BuildUri(new TelegramBotOptions
            {
                ApiBaseUrl = options.ApiBaseUrl,
                RelayBaseUrl = decision.BotBaseUrl
            }, botToken, method);
        }

        return BuildUri(new TelegramBotOptions { ApiBaseUrl = options.ApiBaseUrl }, botToken, method);
    }

    public static Uri ResolveFileUri(
        TelegramBotOptions options,
        ForeignHostOutboundDecision decision,
        string botToken,
        string? method,
        bool upload)
    {
        if (decision.BotRelay && !string.IsNullOrWhiteSpace(decision.BotBaseUrl))
        {
            var action = upload ? "file" : "download";
            return new Uri(new Uri(decision.BotBaseUrl.TrimEnd('/') + "/"), "api/telegram-bot/relay/" + action);
        }

        if (upload)
        {
            return BuildUri(new TelegramBotOptions { ApiBaseUrl = options.ApiBaseUrl }, botToken, method ?? "sendDocument");
        }

        return BuildFileUri(options.ApiBaseUrl, botToken, string.Empty);
    }

    public static Uri BuildFileUri(string? apiBaseUrl, string botToken, string filePath)
    {
        var root = string.IsNullOrWhiteSpace(apiBaseUrl) ? "https://api.telegram.org" : apiBaseUrl.TrimEnd('/');
        return new Uri($"{root}/file/bot{botToken}/{filePath.TrimStart('/')}");
    }

    public static bool IsSafeFilePath(string? filePath)
    {
        if (string.IsNullOrWhiteSpace(filePath) || filePath.Contains("..", StringComparison.Ordinal) || filePath.Contains('\\') || filePath.Contains("://", StringComparison.Ordinal) || filePath.StartsWith('/'))
        {
            return false;
        }

        return filePath.All(character => char.IsLetterOrDigit(character) || character is '/' or '.' or '_' or '-');
    }

    public static bool TryReadRemoteFile(string raw, out string? filePath, out long? fileSize)
    {
        filePath = null;
        fileSize = null;
        try
        {
            using var document = JsonDocument.Parse(string.IsNullOrWhiteSpace(raw) ? "{}" : raw);
            if (!document.RootElement.TryGetProperty("result", out var result))
            {
                return false;
            }

            if (result.TryGetProperty("file_path", out var path) && path.ValueKind == JsonValueKind.String)
            {
                filePath = path.GetString();
            }

            if (result.TryGetProperty("file_size", out var size) && size.TryGetInt64(out var bytes))
            {
                fileSize = bytes;
            }

            return !string.IsNullOrWhiteSpace(filePath);
        }
        catch (JsonException)
        {
            return false;
        }
    }

    public static (string Method, string Field) MediaCall(string? mimeType, bool image)
    {
        if (image || (!string.IsNullOrWhiteSpace(mimeType) && mimeType.StartsWith("image/", StringComparison.OrdinalIgnoreCase) && !mimeType.Contains("svg", StringComparison.OrdinalIgnoreCase)))
        {
            return ("sendPhoto", "photo");
        }

        return ("sendDocument", "document");
    }

    protected virtual async Task SignAsync(HttpRequestMessage request, string? sharedKey, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(sharedKey) || request.Content == null)
        {
            return;
        }

        var mediaType = request.Content.Headers.ContentType?.MediaType ?? "application/json";
        var body = await request.Content.ReadAsByteArrayAsync(cancellationToken);
        var path = request.RequestUri?.AbsolutePath ?? "/api/telegram-bot/relay";
        var timestamp = DateTimeOffset.UtcNow.ToUnixTimeSeconds().ToString();
        var signature = TelegramHmac.ComputeSignature(request.Method.Method, path, timestamp, body, sharedKey);
        var content = new ByteArrayContent(body);
        content.Headers.ContentType = new MediaTypeHeaderValue(mediaType);
        request.Content = content;
        request.Headers.TryAddWithoutValidation(TelegramHmac.SignatureHeader, signature);
        request.Headers.TryAddWithoutValidation(TelegramHmac.TimestampHeader, timestamp);
    }

    protected virtual JsonElement ParsePayload(string? jsonBody)
    {
        if (string.IsNullOrWhiteSpace(jsonBody))
        {
            return JsonSerializer.Deserialize<JsonElement>("{}");
        }

        return JsonSerializer.Deserialize<JsonElement>(jsonBody);
    }

    public sealed class TelegramBotRelayBody
    {
        public string Method { get; set; } = string.Empty;

        public string ApiBaseUrl { get; set; } = string.Empty;

        public JsonElement Payload { get; set; }
    }

    public sealed class FileDownloadBody
    {
        public string? ApiBaseUrl { get; set; }

        public string? FilePath { get; set; }
    }
}
