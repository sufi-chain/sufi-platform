namespace SufiChain.SufiPlatform.SufiCom.Templates;

/// <summary>
/// Wraps HTML email fragments in a document shell whose direction follows the template culture.
/// </summary>
public static class TemplateHtmlDirectionHelper
{
    public static string EnsureLtrDocumentShell(string html, string? culture = null)
    {
        return EnsureDocumentShell(html, culture);
    }

    public static string EnsureDocumentShell(string html, string? culture = null)
    {
        if (string.IsNullOrWhiteSpace(html))
        {
            return html;
        }

        var trimmed = html.Trim();
        if (trimmed.Contains("<html", StringComparison.OrdinalIgnoreCase))
        {
            return trimmed;
        }

        var lang = string.IsNullOrWhiteSpace(culture) ? "en" : culture;
        var dir = IsRightToLeft(culture) ? "rtl" : "ltr";
        return $"""<html dir="{dir}" lang="{lang}"><body dir="{dir}">{trimmed}</body></html>""";
    }

    public static bool IsRightToLeft(string? culture)
    {
        if (string.IsNullOrWhiteSpace(culture))
        {
            return false;
        }

        return culture.StartsWith("fa", StringComparison.OrdinalIgnoreCase)
            || culture.StartsWith("ar", StringComparison.OrdinalIgnoreCase)
            || culture.StartsWith("he", StringComparison.OrdinalIgnoreCase);
    }

    public static string StripHtml(string? html)
    {
        if (string.IsNullOrWhiteSpace(html))
        {
            return string.Empty;
        }

        var withoutTags = RegexReplaceHtmlTags(html);
        return System.Net.WebUtility.HtmlDecode(withoutTags).Trim();
    }

    private static string RegexReplaceHtmlTags(string html)
    {
        var result = System.Text.RegularExpressions.Regex.Replace(html, "<[^>]+>", " ");
        return System.Text.RegularExpressions.Regex.Replace(result, @"\s+", " ").Trim();
    }
}
