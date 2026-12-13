using System.Globalization;

namespace SufiChain.SufiPlatform.HelpDesk.KnowledgeBase;

/// <summary>
/// Public knowledge-base URLs: <c>/kb</c>, <c>/kb/{project}</c>, and <c>/kb/{project}/{language}/...</c>.
/// </summary>
public static class KbPublicPath
{
    public static bool IsKnowledgeBase(string? pathOrUri)
    {
        var path = Normalize(pathOrUri);
        return path.Equals("/kb", StringComparison.OrdinalIgnoreCase)
            || path.StartsWith("/kb/", StringComparison.OrdinalIgnoreCase);
    }

    public static string? ProjectKeyOf(string? pathOrUri)
    {
        var segments = Segments(pathOrUri);
        if (segments.Length < 2 || !segments[0].Equals("kb", StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        return segments[1];
    }

    /// <summary>
    /// Article documents are <c>/kb/{project}/{language}/articles/{slug}</c>.
    /// Those responses are not stored: an unpublished article must not stay on the exact URL.
    /// </summary>
    public static bool IsArticle(string? pathOrUri)
    {
        var segments = Segments(pathOrUri);
        return segments.Length >= 5
            && segments[0].Equals("kb", StringComparison.OrdinalIgnoreCase)
            && segments[3].Equals("articles", StringComparison.OrdinalIgnoreCase);
    }

    public static string? LanguageOf(string? pathOrUri)
    {
        var segments = Segments(pathOrUri);
        if (segments.Length < 3 || string.IsNullOrWhiteSpace(segments[2]))
        {
            return null;
        }

        var language = segments[2].Trim();
        if (language.Length is < 2 or > 16)
        {
            return null;
        }

        foreach (var character in language)
        {
            if (!char.IsLetterOrDigit(character) && character != '-')
            {
                return null;
            }
        }

        return language;
    }

    /// <summary>
    /// HDK-11: swap the language segment of a public KB URL while keeping article/category/search path and query.
    /// Falls back to the project home when the current path is not a language-scoped KB URL.
    /// </summary>
    public static string WithLanguage(string? pathOrUri, string languageCode, string projectSlug)
    {
        if (string.IsNullOrWhiteSpace(projectSlug) || string.IsNullOrWhiteSpace(languageCode))
        {
            return "/kb";
        }

        var language = languageCode.Trim();
        var slug = projectSlug.Trim();
        var absolute = TryAbsolute(pathOrUri, out var uri) ? uri : null;
        var path = absolute?.AbsolutePath ?? Normalize(pathOrUri);
        var segments = path.Split('/', StringSplitOptions.RemoveEmptyEntries);
        if (segments.Length >= 3
            && segments[0].Equals("kb", StringComparison.OrdinalIgnoreCase)
            && segments[1].Equals(slug, StringComparison.OrdinalIgnoreCase)
            && LanguageOf(path) != null)
        {
            segments[2] = language;
            var rebuilt = "/" + string.Join('/', segments);
            var query = absolute?.Query;
            return string.IsNullOrEmpty(query) ? rebuilt : rebuilt + query;
        }

        return $"/kb/{slug}/{language}";
    }

    private static bool TryAbsolute(string? pathOrUri, out Uri uri)
    {
        uri = null!;
        if (string.IsNullOrWhiteSpace(pathOrUri))
        {
            return false;
        }

        return Uri.TryCreate(pathOrUri.Trim(), UriKind.Absolute, out uri!);
    }

    public static bool TryGetDocumentCulture(string? pathOrUri, out KbPublicDocumentCulture culture)
    {
        culture = new KbPublicDocumentCulture();
        var language = LanguageOf(pathOrUri);
        if (string.IsNullOrWhiteSpace(language))
        {
            return false;
        }

        try
        {
            var info = CultureInfo.GetCultureInfo(language);
            var name = info.TwoLetterISOLanguageName;
            if (string.IsNullOrWhiteSpace(name))
            {
                name = info.Name;
            }

            culture = new KbPublicDocumentCulture
            {
                Name = name,
                IsRightToLeft = info.TextInfo.IsRightToLeft
            };
            return true;
        }
        catch (CultureNotFoundException)
        {
            return false;
        }
    }

    public static string Normalize(string? pathOrUri)
    {
        if (string.IsNullOrWhiteSpace(pathOrUri))
        {
            return "/";
        }

        var value = pathOrUri.Trim();
        if (Uri.TryCreate(value, UriKind.Absolute, out var absolute))
        {
            value = absolute.AbsolutePath;
        }

        var hash = value.IndexOf('#');
        if (hash >= 0)
        {
            value = value[..hash];
        }

        var query = value.IndexOf('?');
        if (query >= 0)
        {
            value = value[..query];
        }

        if (!value.StartsWith('/'))
        {
            value = "/" + value;
        }

        if (value.Length > 1)
        {
            value = value.TrimEnd('/');
        }

        return value;
    }

    private static string[] Segments(string? pathOrUri)
    {
        return Normalize(pathOrUri)
            .Split('/', StringSplitOptions.RemoveEmptyEntries);
    }
}

/// <summary>
/// A full document reload is required when the reader enters or leaves the knowledge base,
/// or when the article language in the URL changes. The console shell and its culture stay
/// on the first document otherwise.
/// </summary>
public static class KbPublicNavigation
{
    public static bool RequiresDocumentReload(string? currentUri, string? targetUri)
    {
        var currentIsKb = KbPublicPath.IsKnowledgeBase(currentUri);
        var targetIsKb = KbPublicPath.IsKnowledgeBase(targetUri);
        if (currentIsKb != targetIsKb)
        {
            return true;
        }

        if (!targetIsKb)
        {
            return false;
        }

        return !string.Equals(
            KbPublicPath.LanguageOf(currentUri),
            KbPublicPath.LanguageOf(targetUri),
            StringComparison.OrdinalIgnoreCase);
    }
}

/// <summary>
/// Culture of a public knowledge-base request, stored in <c>HttpContext.Items</c> so the host
/// document can emit matching <c>lang</c> and <c>dir</c>.
/// </summary>
public sealed class KbPublicDocumentCulture
{
    public const string ItemKey = "Sufi.KnowledgeBase.DocumentCulture";

    public string Name { get; set; } = string.Empty;

    public bool IsRightToLeft { get; set; }
}
