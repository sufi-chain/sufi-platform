namespace SufiChain.SufiPlatform.SufiCom.Chat.Blazor.Public.Services;

/// <summary>
/// Picks the URL a chat hub client should open.
/// A Blazor Server circuit runs inside the site process. It must not dial the public
/// site URL, because that path leaves the process and comes back through the CDN and proxy.
/// The browser client keeps the public URL.
/// </summary>
public static class ChatHubEndpointUrl
{
    public static string Resolve(
        Uri publicHubUri,
        string? internalBaseUrl,
        IEnumerable<string>? serverAddresses,
        bool useLoopback,
        Guid? tenantId = null)
    {
        ArgumentNullException.ThrowIfNull(publicHubUri);

        if (TryCombine(internalBaseUrl, publicHubUri, out var configured))
        {
            return AppendTenant(new Uri(configured), tenantId);
        }

        if (useLoopback && TryPickLoopback(serverAddresses, out var scheme, out var port))
        {
            var builder = new UriBuilder(publicHubUri)
            {
                Scheme = scheme,
                Host = "127.0.0.1",
                Port = port
            };
            return AppendTenant(builder.Uri, tenantId);
        }

        return AppendTenant(publicHubUri, tenantId);
    }

    /// <summary>
    /// Loopback hub calls have no public host, so domain tenant resolution does not run.
    /// <c>__tenant</c> is the id the circuit already resolved. It selects the database;
    /// join still requires the visitor token or an operator permission.
    /// </summary>
    public static string AppendTenant(Uri hubUri, Guid? tenantId)
    {
        ArgumentNullException.ThrowIfNull(hubUri);
        if (tenantId is not Guid id || id == Guid.Empty)
        {
            return hubUri.AbsoluteUri;
        }

        var builder = new UriBuilder(hubUri);
        var query = builder.Query.TrimStart('?');
        var tenant = "__tenant=" + id.ToString("N");
        if (query.Contains("__tenant=", StringComparison.OrdinalIgnoreCase))
        {
            return builder.Uri.AbsoluteUri;
        }

        builder.Query = string.IsNullOrEmpty(query) ? tenant : query + "&" + tenant;
        return builder.Uri.AbsoluteUri;
    }

    public static bool TryPickLoopback(IEnumerable<string>? serverAddresses, out string scheme, out int port)
    {
        scheme = "http";
        port = 0;
        if (serverAddresses == null)
        {
            return false;
        }

        string? httpsScheme = null;
        var httpsPort = 0;
        foreach (var address in serverAddresses)
        {
            if (!TryParseAddress(address, out var candidateScheme, out var candidatePort))
            {
                continue;
            }

            if (candidateScheme.Equals(Uri.UriSchemeHttp, StringComparison.OrdinalIgnoreCase))
            {
                scheme = candidateScheme;
                port = candidatePort;
                return true;
            }

            if (httpsScheme == null)
            {
                httpsScheme = candidateScheme;
                httpsPort = candidatePort;
            }
        }

        if (httpsScheme == null)
        {
            return false;
        }

        scheme = httpsScheme;
        port = httpsPort;
        return true;
    }

    private static bool TryCombine(string? internalBaseUrl, Uri publicHubUri, out string hubUrl)
    {
        hubUrl = string.Empty;
        if (string.IsNullOrWhiteSpace(internalBaseUrl) ||
            !Uri.TryCreate(internalBaseUrl.Trim(), UriKind.Absolute, out var baseUri))
        {
            return false;
        }

        var path = publicHubUri.PathAndQuery;
        if (string.IsNullOrEmpty(path))
        {
            path = "/";
        }

        hubUrl = new Uri(baseUri, path).AbsoluteUri;
        return true;
    }

    private static bool TryParseAddress(string? address, out string scheme, out int port)
    {
        scheme = string.Empty;
        port = 0;
        if (string.IsNullOrWhiteSpace(address))
        {
            return false;
        }

        var normalized = address.Trim()
            .Replace("://*", "://127.0.0.1", StringComparison.Ordinal)
            .Replace("://+", "://127.0.0.1", StringComparison.Ordinal)
            .Replace("://[::]", "://127.0.0.1", StringComparison.Ordinal)
            .Replace("://0.0.0.0", "://127.0.0.1", StringComparison.Ordinal);

        if (!Uri.TryCreate(normalized, UriKind.Absolute, out var uri) || uri.Port <= 0)
        {
            return false;
        }

        scheme = uri.Scheme;
        port = uri.Port;
        return true;
    }
}
