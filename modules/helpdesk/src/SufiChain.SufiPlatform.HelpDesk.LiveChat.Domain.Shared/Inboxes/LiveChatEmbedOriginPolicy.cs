using System.Text;

namespace SufiChain.SufiPlatform.HelpDesk.LiveChat.Inboxes;

/// <summary>
/// Shared allow-list check for the visitor chat page, the public visitor API, and the chat hub.
/// TouristPanel (iframe) and a future vanilla widget both use this type.
/// </summary>
/// <remarks>
/// <para>
/// Default when <c>AllowedOrigins</c> is empty, the embed token is missing, or the token
/// does not match an inbox: the host itself only.
/// </para>
/// <para>
/// The chat page sends <c>Content-Security-Policy: frame-ancestors 'self'</c>.
/// A browser <c>Origin</c> equal to the request host is allowed, so the hosted chat page
/// and an iframe of that page can call the API. Any other origin is refused.
/// A missing <c>Origin</c> is allowed: browsers omit it on some same-origin GETs and
/// non-browser clients do not send it, and they do send it on cross-origin fetch and on POST.
/// The opaque origin <c>null</c> is refused.
/// </para>
/// <para>
/// A non-empty list adds those exact <c>http</c>/<c>https</c> origins on top of the host.
/// The chat hub uses the same rule. A cross-origin widget passes <c>embedToken</c> on the
/// hub URL (<c>/signalr-hubs/chat?embedToken=</c>) and on visitor API URLs so the preflight
/// can see the inbox. Same-origin operator and iframe connections send no third-party origin
/// and stay allowed.
/// </para>
/// </remarks>
public static class LiveChatEmbedOriginPolicy
{
    public const string VisitorChatPagePath = "/support/chat";

    public const string VisitorApiPrefix = "/api/public/livechat";

    /// <summary>Must match the chat hub route. The widget appends <c>?embedToken=</c>.</summary>
    public const string ChatHubPath = "/signalr-hubs/chat";

    public const string EmbedTokenQueryParameter = "embedToken";

    public const string EmbedTokenHeaderName = "X-LiveChat-Embed-Token";

    public const string FrameAncestorsDirectiveName = "frame-ancestors";

    public static bool IsVisitorChatPage(string? path)
        => MatchesPath(path, VisitorChatPagePath);

    public static bool IsVisitorApi(string? path)
        => MatchesPath(path, VisitorApiPrefix);

    public static bool IsChatHub(string? path)
        => MatchesPath(path, ChatHubPath);

    /// <summary>
    /// <c>frame-ancestors 'self'</c> plus each valid allow-list origin.
    /// Invalid entries, including <c>*</c>, are dropped so they cannot break the header.
    /// </summary>
    public static string BuildFrameAncestorsDirective(IEnumerable<string>? allowedOrigins)
    {
        var builder = new StringBuilder(FrameAncestorsDirectiveName);
        builder.Append(" 'self'");
        foreach (var origin in EnumerateAllowedOrigins(allowedOrigins))
        {
            builder.Append(' ').Append(origin);
        }

        return builder.ToString();
    }

    /// <summary>Replaces an existing <c>frame-ancestors</c> directive, or appends one.</summary>
    public static string MergeFrameAncestors(string? existingContentSecurityPolicy, string frameAncestorsDirective)
    {
        if (string.IsNullOrWhiteSpace(existingContentSecurityPolicy))
        {
            return frameAncestorsDirective;
        }

        var kept = new List<string>();
        foreach (var part in existingContentSecurityPolicy.Split(';'))
        {
            var trimmed = part.Trim();
            if (trimmed.Length == 0)
            {
                continue;
            }

            if (trimmed.StartsWith(FrameAncestorsDirectiveName, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            kept.Add(trimmed);
        }

        kept.Add(frameAncestorsDirective);
        return string.Join("; ", kept);
    }

    /// <summary>
    /// True when the caller may use this inbox.
    /// Null or empty <paramref name="allowedOrigins"/> allows only <paramref name="hostOrigin"/>
    /// and a missing <c>Origin</c>.
    /// </summary>
    public static bool IsCallerAllowed(
        IEnumerable<string>? allowedOrigins,
        string? requestOrigin,
        string? hostOrigin)
    {
        if (string.IsNullOrWhiteSpace(requestOrigin))
        {
            return true;
        }

        if (string.Equals(requestOrigin.Trim(), "null", StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        var normalizedRequest = TryNormalizeHttpOrigin(requestOrigin);
        if (normalizedRequest is null)
        {
            return false;
        }

        var normalizedHost = TryNormalizeHttpOrigin(hostOrigin);
        if (normalizedHost is not null
            && string.Equals(normalizedRequest, normalizedHost, StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        foreach (var allowed in EnumerateAllowedOrigins(allowedOrigins))
        {
            if (string.Equals(normalizedRequest, allowed, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }

    public static bool IsCrossOrigin(string? requestOrigin, string? hostOrigin)
    {
        if (string.IsNullOrWhiteSpace(requestOrigin)
            || string.Equals(requestOrigin.Trim(), "null", StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        var normalizedRequest = TryNormalizeHttpOrigin(requestOrigin);
        var normalizedHost = TryNormalizeHttpOrigin(hostOrigin);
        if (normalizedRequest is null || normalizedHost is null)
        {
            return false;
        }

        return !string.Equals(normalizedRequest, normalizedHost, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Origin safe to put in <c>frame-ancestors</c>.
    /// Absolute HTTP(S) URLs keep their own authority. A bare host uses <paramref name="schemeTemplate"/>.
    /// </summary>
    public static string? ToFrameAncestorOrigin(string? value, string? schemeTemplate = null)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        var direct = TryNormalizeHttpOrigin(value);
        if (direct != null)
        {
            return direct;
        }

        var trimmed = value.Trim();
        if (Uri.TryCreate(trimmed, UriKind.Absolute, out var absolute)
            && IsHttpScheme(absolute.Scheme))
        {
            return TryNormalizeHttpOrigin(absolute.GetLeftPart(UriPartial.Authority));
        }

        if (string.IsNullOrWhiteSpace(schemeTemplate)
            || !Uri.TryCreate(schemeTemplate.Trim(), UriKind.Absolute, out var template)
            || !IsHttpScheme(template.Scheme)
            || trimmed.IndexOfAny(new[] { ' ', '/', '\\', '?', '#', ';', ',', '\'', '"', '@' }) >= 0)
        {
            return null;
        }

        var port = template.IsDefaultPort ? string.Empty : ":" + template.Port;
        return TryNormalizeHttpOrigin(template.Scheme + "://" + trimmed + port);
    }

    /// <summary>
    /// Origin stored on an inbox. A bare host becomes <c>https://host</c>.
    /// Anything that is not an exact HTTP(S) origin is rejected by the caller.
    /// </summary>
    public static string? NormalizeAllowedOriginForSave(string? value)
    {
        var direct = TryNormalizeHttpOrigin(value);
        if (direct != null)
        {
            return direct;
        }

        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        var trimmed = value.Trim();
        if (trimmed.Contains("://", StringComparison.Ordinal) ||
            trimmed.IndexOfAny(new[] { '/', '\\', ' ', '?', '#', '@' }) >= 0)
        {
            return null;
        }

        return TryNormalizeHttpOrigin("https://" + trimmed);
    }

    /// <summary>Exact <c>http</c> or <c>https</c> origin, or null when the value is not safe to emit.</summary>
    public static string? TryNormalizeHttpOrigin(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        var trimmed = value.Trim();
        if (trimmed.IndexOfAny(new[] { ' ', '\r', '\n', ';', ',', '\'', '"', '\\' }) >= 0)
        {
            return null;
        }

        if (!Uri.TryCreate(trimmed, UriKind.Absolute, out var uri))
        {
            return null;
        }

        if (!IsHttpScheme(uri.Scheme))
        {
            return null;
        }

        if (!string.IsNullOrEmpty(uri.UserInfo) || string.IsNullOrEmpty(uri.Host))
        {
            return null;
        }

        // A wildcard host such as https://*.x.com is not an origin a browser can frame from.
        if (uri.Host.Contains('*') || uri.IdnHost.Contains('*'))
        {
            return null;
        }

        if (uri.AbsolutePath.Length > 1 || !string.IsNullOrEmpty(uri.Query) || !string.IsNullOrEmpty(uri.Fragment))
        {
            return null;
        }

        var authority = uri.GetLeftPart(UriPartial.Authority);
        if (string.IsNullOrEmpty(authority)
            || authority.IndexOfAny(new[] { ' ', ';', ',', '\'', '"', '\\' }) >= 0)
        {
            return null;
        }

        return authority;
    }

    public static IReadOnlyList<string> EnumerateAllowedOrigins(IEnumerable<string>? allowedOrigins)
    {
        if (allowedOrigins is null)
        {
            return Array.Empty<string>();
        }

        var results = new List<string>();
        foreach (var candidate in allowedOrigins)
        {
            if (results.Count >= LiveChatConsts.MaxAllowedOriginsCount)
            {
                break;
            }

            var normalized = TryNormalizeHttpOrigin(candidate);
            if (normalized is null)
            {
                continue;
            }

            var alreadyPresent = false;
            foreach (var existing in results)
            {
                if (string.Equals(existing, normalized, StringComparison.OrdinalIgnoreCase))
                {
                    alreadyPresent = true;
                    break;
                }
            }

            if (!alreadyPresent)
            {
                results.Add(normalized);
            }
        }

        return results;
    }

    public static bool TryReadTranscriptSessionId(string? path, out Guid chatSessionId)
    {
        chatSessionId = Guid.Empty;
        const string prefix = VisitorApiPrefix + "/transcript/";
        if (string.IsNullOrEmpty(path)
            || !path.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        var remainder = path.Substring(prefix.Length).Trim('/');
        var slash = remainder.IndexOf('/');
        if (slash >= 0)
        {
            remainder = remainder.Substring(0, slash);
        }

        return Guid.TryParse(remainder, out chatSessionId) && chatSessionId != Guid.Empty;
    }

    private static bool IsHttpScheme(string scheme)
        => string.Equals(scheme, Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase)
           || string.Equals(scheme, Uri.UriSchemeHttp, StringComparison.OrdinalIgnoreCase);

    private static bool MatchesPath(string? path, string prefix)
    {
        if (string.IsNullOrEmpty(path))
        {
            return false;
        }

        if (path.Equals(prefix, StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        return path.StartsWith(prefix + "/", StringComparison.OrdinalIgnoreCase);
    }
}
