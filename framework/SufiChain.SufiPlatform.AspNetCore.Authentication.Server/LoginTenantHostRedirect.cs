namespace SufiChain.SufiPlatform.AspNetCore.Authentication.Server;

/// <summary>
/// Builds an absolute post-login URL on the tenant's primary host.
/// Stays on the request host when that host is already the primary host,
/// or when the path is not a local application path.
/// </summary>
public static class LoginTenantHostRedirect
{
    public static string? Build(string? primaryHost, string requestHost, string scheme, string localPath)
    {
        if (string.IsNullOrWhiteSpace(primaryHost) || string.IsNullOrWhiteSpace(scheme))
        {
            return null;
        }

        if (string.Equals(primaryHost.Trim().TrimEnd('.'), requestHost.Trim().TrimEnd('.'), StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        if (string.IsNullOrEmpty(localPath) || !localPath.StartsWith('/') || localPath.StartsWith("//") || localPath.Contains('\\'))
        {
            return null;
        }

        return scheme + "://" + primaryHost.Trim().TrimEnd('.') + localPath;
    }
}
