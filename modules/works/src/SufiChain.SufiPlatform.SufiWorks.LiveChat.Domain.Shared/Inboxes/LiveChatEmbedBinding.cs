namespace SufiChain.SufiPlatform.SufiWorks.LiveChat.Inboxes;

/// <summary>
/// Decides whether an embed token may be used for this request.
/// A mismatch is reported as a reason for logs. Callers show the visitor the same
/// unavailable chat as an unknown token.
/// </summary>
public static class LiveChatEmbedBinding
{
    public const string CrossTenant = "CrossTenant";

    public const string SiteMismatch = "SiteMismatch";

    public static string? Reject(
        Guid? requestTenantId,
        Guid? inboxTenantId,
        string? embeddingOrigin,
        string? consoleHostOrigin,
        IEnumerable<string>? allowedOrigins,
        IEnumerable<string>? tenantHostOrigins,
        bool requestHostIsConsoleOrTenant)
    {
        if (requestTenantId.HasValue && requestTenantId != inboxTenantId)
        {
            return CrossTenant;
        }

        if (string.IsNullOrWhiteSpace(embeddingOrigin))
        {
            return requestHostIsConsoleOrTenant ? null : SiteMismatch;
        }

        if (LiveChatEmbedOriginPolicy.IsCallerAllowed(allowedOrigins, embeddingOrigin, consoleHostOrigin))
        {
            return null;
        }

        var normalized = LiveChatEmbedOriginPolicy.TryNormalizeHttpOrigin(embeddingOrigin);
        if (normalized != null)
        {
            foreach (var host in tenantHostOrigins ?? [])
            {
                var tenantHost = LiveChatEmbedOriginPolicy.TryNormalizeHttpOrigin(host);
                if (tenantHost != null &&
                    string.Equals(normalized, tenantHost, StringComparison.OrdinalIgnoreCase))
                {
                    return null;
                }
            }
        }

        return SiteMismatch;
    }

    public static bool RequestHostIsConsoleOrTenantHost(
        string? requestHostOrigin,
        string? consoleHostOrigin,
        IEnumerable<string>? tenantHostOrigins)
    {
        var request = LiveChatEmbedOriginPolicy.TryNormalizeHttpOrigin(requestHostOrigin);
        if (request == null)
        {
            return false;
        }

        var console = LiveChatEmbedOriginPolicy.TryNormalizeHttpOrigin(consoleHostOrigin);
        if (console != null && string.Equals(request, console, StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        foreach (var host in tenantHostOrigins ?? [])
        {
            var tenantHost = LiveChatEmbedOriginPolicy.TryNormalizeHttpOrigin(host);
            if (tenantHost != null && string.Equals(request, tenantHost, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }
}
