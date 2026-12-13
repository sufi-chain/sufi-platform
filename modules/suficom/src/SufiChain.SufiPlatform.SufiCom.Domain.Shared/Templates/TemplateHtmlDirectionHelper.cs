namespace SufiChain.SufiPlatform.SufiCom.Templates;

/// <summary>
/// Ensures HTML email templates use an LTR document shell.
/// </summary>
public static class TemplateHtmlDirectionHelper
{
    public static string EnsureLtrDocumentShell(string html, string? culture = null)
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
        return $"""<html dir="ltr" lang="{lang}"><body dir="ltr">{trimmed}</body></html>""";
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
