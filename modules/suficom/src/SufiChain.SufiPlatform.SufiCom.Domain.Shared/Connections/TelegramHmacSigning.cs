using System.Net.Http.Headers;

namespace SufiChain.SufiPlatform.SufiCom.Connections;

public interface ITelegramHmacKeyProvider
{
    string? GetSharedKey();
}

/// <summary>
/// Signs an outbound relay request with <see cref="TelegramHmac"/>. An empty key leaves the request unsigned.
/// </summary>
public class TelegramHmacSigningHandler : DelegatingHandler
{
    private readonly ITelegramHmacKeyProvider _keys;

    public TelegramHmacSigningHandler(ITelegramHmacKeyProvider keys)
    {
        _keys = keys;
    }

    protected override async Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken)
    {
        var sharedKey = _keys.GetSharedKey();
        if (!string.IsNullOrWhiteSpace(sharedKey))
        {
            var body = await BufferContentAsync(request, cancellationToken);
            var timestamp = DateTimeOffset.UtcNow.ToUnixTimeSeconds().ToString();
            var signature = TelegramHmac.ComputeSignature(
                request.Method.Method,
                request.RequestUri?.AbsolutePath ?? "/",
                timestamp,
                body,
                sharedKey);
            request.Headers.Remove(TelegramHmac.SignatureHeader);
            request.Headers.Remove(TelegramHmac.TimestampHeader);
            request.Headers.TryAddWithoutValidation(TelegramHmac.SignatureHeader, signature);
            request.Headers.TryAddWithoutValidation(TelegramHmac.TimestampHeader, timestamp);
        }

        return await base.SendAsync(request, cancellationToken);
    }

    private static async Task<byte[]> BufferContentAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken)
    {
        if (request.Content == null)
        {
            return Array.Empty<byte>();
        }

        var mediaType = request.Content.Headers.ContentType?.MediaType;
        var originalHeaders = request.Content.Headers
            .ToDictionary(header => header.Key, header => header.Value.ToArray());
        var body = await request.Content.ReadAsByteArrayAsync();
        var buffered = new ByteArrayContent(body);
        foreach (var header in originalHeaders)
        {
            buffered.Headers.TryAddWithoutValidation(header.Key, header.Value);
        }

        if (mediaType != null && buffered.Headers.ContentType == null)
        {
            buffered.Headers.ContentType = new MediaTypeHeaderValue(mediaType);
        }

        request.Content = buffered;
        return body;
    }
}
