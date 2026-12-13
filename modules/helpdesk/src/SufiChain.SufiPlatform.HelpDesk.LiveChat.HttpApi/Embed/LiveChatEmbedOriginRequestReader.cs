using System.Text.Json;
using Microsoft.AspNetCore.Http;
using SufiChain.SufiPlatform.HelpDesk.LiveChat.Inboxes;

namespace SufiChain.SufiPlatform.HelpDesk.LiveChat;

/// <summary>Reads the embed token and chat session id without consuming the request body.</summary>
public static class LiveChatEmbedOriginRequestReader
{
    public const int MaxJsonBytes = 1024 * 1024;

    public static string? ReadQueryOrHeader(HttpRequest request)
    {
        if (request.Query.TryGetValue(LiveChatEmbedOriginPolicy.EmbedTokenQueryParameter, out var queryToken))
        {
            var value = queryToken.ToString();
            if (!string.IsNullOrWhiteSpace(value))
            {
                return value.Trim();
            }
        }

        if (request.Headers.TryGetValue(LiveChatEmbedOriginPolicy.EmbedTokenHeaderName, out var headerToken))
        {
            var value = headerToken.ToString();
            if (!string.IsNullOrWhiteSpace(value) && value.IndexOfAny(new[] { '\r', '\n' }) < 0)
            {
                return value.Trim();
            }
        }

        return null;
    }

    public static async Task<(string? EmbedToken, Guid? ChatSessionId)> ReadAsync(
        HttpRequest request,
        CancellationToken cancellationToken = default)
    {
        var embedToken = ReadQueryOrHeader(request);
        Guid? chatSessionId = null;
        if (LiveChatEmbedOriginPolicy.TryReadTranscriptSessionId(request.Path.Value, out var routeSessionId))
        {
            chatSessionId = routeSessionId;
        }

        if (embedToken is not null && chatSessionId.HasValue)
        {
            return (embedToken, chatSessionId);
        }

        if (!HttpMethods.IsPost(request.Method)
            && !HttpMethods.IsPut(request.Method)
            && !HttpMethods.IsPatch(request.Method))
        {
            return (embedToken, chatSessionId);
        }

        var contentType = request.ContentType;
        if (string.IsNullOrEmpty(contentType)
            || contentType.IndexOf("json", StringComparison.OrdinalIgnoreCase) < 0)
        {
            return (embedToken, chatSessionId);
        }

        if (request.ContentLength is > MaxJsonBytes)
        {
            return (embedToken, chatSessionId);
        }

        var (bodyToken, bodySessionId) = await TryReadJsonAsync(request, cancellationToken);
        return (embedToken ?? bodyToken, chatSessionId ?? bodySessionId);
    }

    private static async Task<(string? EmbedToken, Guid? ChatSessionId)> TryReadJsonAsync(
        HttpRequest request,
        CancellationToken cancellationToken)
    {
        request.EnableBuffering();
        if (request.Body.CanSeek)
        {
            request.Body.Position = 0;
        }

        using var buffer = new MemoryStream();
        var chunk = new byte[8192];
        var total = 0;
        while (true)
        {
            var read = await request.Body.ReadAsync(chunk, cancellationToken);
            if (read == 0)
            {
                break;
            }

            total += read;
            if (total > MaxJsonBytes)
            {
                if (request.Body.CanSeek)
                {
                    request.Body.Position = 0;
                }

                return (null, null);
            }

            buffer.Write(chunk, 0, read);
        }

        if (request.Body.CanSeek)
        {
            request.Body.Position = 0;
        }

        if (buffer.Length == 0)
        {
            return (null, null);
        }

        try
        {
            buffer.Position = 0;
            using var document = await JsonDocument.ParseAsync(buffer, cancellationToken: cancellationToken);
            if (document.RootElement.ValueKind != JsonValueKind.Object)
            {
                return (null, null);
            }

            string? embedToken = null;
            Guid? chatSessionId = null;
            foreach (var property in document.RootElement.EnumerateObject())
            {
                if (property.Value.ValueKind != JsonValueKind.String)
                {
                    continue;
                }

                if (embedToken is null
                    && property.Name.Equals("embedToken", StringComparison.OrdinalIgnoreCase))
                {
                    var value = property.Value.GetString();
                    if (!string.IsNullOrWhiteSpace(value))
                    {
                        embedToken = value.Trim();
                    }
                }

                if (chatSessionId is null
                    && property.Name.Equals("chatSessionId", StringComparison.OrdinalIgnoreCase)
                    && Guid.TryParse(property.Value.GetString(), out var parsed)
                    && parsed != Guid.Empty)
                {
                    chatSessionId = parsed;
                }
            }

            return (embedToken, chatSessionId);
        }
        catch (JsonException)
        {
            return (null, null);
        }
    }
}
