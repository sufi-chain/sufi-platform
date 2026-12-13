using SufiChain.SufiPlatform.SufiCom.Connections;

namespace SufiChain.SufiPlatform.SufiFinance.Payments;

/// <summary>
/// Rewrites an allowlisted provider request to the ForeignHost relay and signs the exact relay
/// request. An empty relay base URL preserves direct provider access.
/// </summary>
public abstract class PaymentRelaySigningHandlerBase : DelegatingHandler
{
    public const string SignatureHeader = "X-Sufi-Signature";
    public const string TimestampHeader = "X-Sufi-Timestamp";

    private readonly string? _relayBaseUrl;
    private readonly string? _sharedKey;

    protected PaymentRelaySigningHandlerBase(string? relayBaseUrl, string? sharedKey)
    {
        _relayBaseUrl = relayBaseUrl;
        _sharedKey = sharedKey;
    }

    protected override async Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(_relayBaseUrl))
        {
            return await base.SendAsync(request, cancellationToken);
        }

        if (string.IsNullOrWhiteSpace(_sharedKey))
        {
            throw new InvalidOperationException(
                "ForeignHost:Hmac:SharedKey is required when ForeignHost:Payments:BaseUrl is configured.");
        }

        if (request.RequestUri is not { IsAbsoluteUri: true } providerUri ||
            !TryBuildRelayPath(providerUri, out var relayPath))
        {
            throw new InvalidOperationException(
                $"The payment provider URI '{request.RequestUri}' is not allowed through the ForeignHost relay.");
        }

        if (!Uri.TryCreate(_relayBaseUrl, UriKind.Absolute, out var relayBaseUri) ||
            relayBaseUri.Scheme != Uri.UriSchemeHttps)
        {
            throw new InvalidOperationException(
                "ForeignHost:Payments:BaseUrl must be an absolute HTTPS URL.");
        }

        request.RequestUri = new Uri(
            relayBaseUri.GetLeftPart(UriPartial.Authority).TrimEnd('/') + relayPath,
            UriKind.Absolute);

        var body = await BufferContentAsync(request, cancellationToken);
        var timestamp = DateTimeOffset.UtcNow.ToUnixTimeSeconds().ToString();
        var signature = TelegramHmac.ComputeSignature(
            request.Method.Method,
            request.RequestUri.AbsolutePath,
            timestamp,
            body,
            _sharedKey);

        request.Headers.Remove(SignatureHeader);
        request.Headers.Remove(TimestampHeader);
        request.Headers.TryAddWithoutValidation(SignatureHeader, signature);
        request.Headers.TryAddWithoutValidation(TimestampHeader, timestamp);

        return await base.SendAsync(request, cancellationToken);
    }

    protected abstract bool TryBuildRelayPath(Uri providerUri, out string relayPath);

    protected static bool HasOrigin(Uri uri, string configuredBaseUrl)
    {
        if (!Uri.TryCreate(configuredBaseUrl, UriKind.Absolute, out var configured) ||
            configured.Scheme != Uri.UriSchemeHttps)
        {
            return false;
        }

        return uri.Scheme == Uri.UriSchemeHttps &&
               uri.Port == configured.Port &&
               string.Equals(uri.Host, configured.Host, StringComparison.OrdinalIgnoreCase);
    }

    protected static string EscapeProviderPath(Uri providerUri) =>
        string.Join(
            '/',
            providerUri.AbsolutePath
                .Split('/', StringSplitOptions.RemoveEmptyEntries)
                .Select(Uri.EscapeDataString));

    private static async Task<byte[]> BufferContentAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken)
    {
        if (request.Content == null)
        {
            return Array.Empty<byte>();
        }

        var originalHeaders = request.Content.Headers
            .ToDictionary(header => header.Key, header => header.Value.ToArray());
        var body = await request.Content.ReadAsByteArrayAsync(cancellationToken);
        var buffered = new ByteArrayContent(body);
        foreach (var header in originalHeaders)
        {
            buffered.Headers.TryAddWithoutValidation(header.Key, header.Value);
        }

        request.Content = buffered;
        return body;
    }
}
