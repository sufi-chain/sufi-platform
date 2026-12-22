using System;
using System.Linq;

namespace SufiChain.SufiPlatform.AspNetCore.Auditing;

/// <summary>
/// Shared HTTP-method inference and whitelist/blacklist checks for audit logging.
/// </summary>
public static class SufiAuditHttpMethod
{
    public static string InferFromMethodName(string? methodName)
    {
        if (string.IsNullOrEmpty(methodName))
        {
            return "Invoke";
        }

        var name = methodName.ToUpperInvariant();
        if (name.StartsWith("DELETE"))
        {
            return "DELETE";
        }

        if (name.StartsWith("CREATE") || name.StartsWith("ADD") || name.StartsWith("UPDATE") ||
            name.StartsWith("REMOVE") || name.StartsWith("PASTE") || name.StartsWith("CUT") ||
            name.StartsWith("COPY") || name.StartsWith("MOVE") || name.StartsWith("UPLOAD"))
        {
            return "POST";
        }

        if (name.StartsWith("GET") || name.StartsWith("FIND") || name.StartsWith("LIST") ||
            name.StartsWith("SEARCH") || name.StartsWith("DOWNLOAD"))
        {
            return "GET";
        }

        return "Invoke";
    }

    public static bool ShouldAudit(string? httpMethod, SufiAuditingHttpMethodFilterOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

        var method = httpMethod ?? string.Empty;
        if (options.WhitelistedHttpMethods is { Count: > 0 } whitelist)
        {
            return whitelist.Any(item => string.Equals(item, method, StringComparison.OrdinalIgnoreCase));
        }

        return !options.BlacklistedHttpMethods.Any(item =>
            string.Equals(item, method, StringComparison.OrdinalIgnoreCase));
    }

    public static bool ShouldApplyFilter(bool alwaysLogOnException, bool hasError)
    {
        return !alwaysLogOnException || !hasError;
    }
}
