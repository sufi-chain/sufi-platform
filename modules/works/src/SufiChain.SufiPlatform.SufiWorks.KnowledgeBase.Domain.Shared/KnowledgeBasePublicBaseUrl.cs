using System;

namespace SufiChain.SufiPlatform.SufiWorks.KnowledgeBase;

/// <summary>
/// Public site origin for a knowledge-base article.
/// <see cref="PublicHostUrlKey"/> is the public host. The OpenIddict public-host root is the
/// same origin when that key is unset. A verified custom domain replaces the host and keeps
/// the public host's scheme and port. The console <c>AppUrl</c> root is not a public site.
/// </summary>
public static class KnowledgeBasePublicBaseUrl
{
    public const string PublicHostUrlKey = "App:PublicHostUrl";

    public const string PublicHostRootUrlKey = "OpenIddict:Applications:SufiPlatform_PublicHost:RootUrl";

    public static string? Resolve(string? publicHostUrl, string? publicHostRootUrl, string? customHost)
    {
        var template = First(publicHostUrl, publicHostRootUrl);
        var custom = Origin(customHost, template);
        return custom ?? Origin(template, template);
    }

    public static string? Article(string? baseUrl, string? projectSlug, string? languageCode, string? slug)
    {
        var origin = Origin(baseUrl, baseUrl);
        if (origin == null || !IsSegment(projectSlug) || !IsSegment(languageCode) || !IsSegment(slug))
        {
            return null;
        }

        return origin + "/kb/" + projectSlug + "/" + languageCode + "/articles/" + slug;
    }

    public static string? Origin(string? value, string? schemeTemplate)
    {
        if (!IsSafe(value))
        {
            return null;
        }

        var trimmed = value!.Trim();
        if (Uri.TryCreate(trimmed, UriKind.Absolute, out var absolute) && IsHttp(absolute))
        {
            return absolute.GetLeftPart(UriPartial.Authority);
        }

        if (!IsSafe(schemeTemplate)
            || !Uri.TryCreate(schemeTemplate!.Trim(), UriKind.Absolute, out var template)
            || !IsHttp(template)
            || trimmed.IndexOfAny(new[] { '/', '\\', '?', '#', '@' }) >= 0)
        {
            return null;
        }

        var port = template.IsDefaultPort ? string.Empty : ":" + template.Port.ToString(System.Globalization.CultureInfo.InvariantCulture);
        var origin = template.Scheme + "://" + trimmed + port;
        return Uri.TryCreate(origin, UriKind.Absolute, out var built) && IsHttp(built)
            ? built.GetLeftPart(UriPartial.Authority)
            : null;
    }

    private static string? First(string? primary, string? fallback) =>
        string.IsNullOrWhiteSpace(primary) ? fallback : primary;

    private static bool IsSegment(string? value) =>
        !string.IsNullOrWhiteSpace(value) && value!.IndexOfAny(new[] { '/', '\\', '?', '#', ' ' }) < 0;

    private static bool IsSafe(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return false;
        }

        return value!.IndexOfAny(new[] { '*', ' ', '\r', '\n', ';', ',', '\'', '"', '\\' }) < 0;
    }

    private static bool IsHttp(Uri uri) =>
        uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps;
}
