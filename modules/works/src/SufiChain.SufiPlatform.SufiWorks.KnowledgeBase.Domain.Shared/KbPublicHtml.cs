using System.Net;
using System.Text.RegularExpressions;

namespace SufiChain.SufiPlatform.SufiWorks.KnowledgeBase;

/// <summary>
/// Public knowledge-base HTML. Highlighting wraps text only, and only with <c>mark</c>.
/// </summary>
public static class KbPublicHtml
{
    public static bool IsHtml(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return false;
        }

        var trimmed = value.TrimStart();
        return trimmed.Length > 2 && trimmed[0] == '<' && trimmed.IndexOf('>') > 1;
    }

    /// <summary>
    /// When storage holds entity-escaped markup (<c>&amp;lt;p&amp;gt;…</c>), decode one level so
    /// <see cref="IsHtml"/> can treat it as HTML. Leaves real HTML and plain markdown alone.
    /// </summary>
    public static string UnescapeOnceIfEncodedHtml(string? value)
    {
        if (string.IsNullOrEmpty(value) || IsHtml(value))
        {
            return value ?? string.Empty;
        }

        var decoded = WebUtility.HtmlDecode(value);
        if (!string.Equals(decoded, value, StringComparison.Ordinal) && IsHtml(decoded))
        {
            return decoded;
        }

        return value;
    }

    public static string Highlight(string? value, string? query)
    {
        if (string.IsNullOrEmpty(value) || string.IsNullOrWhiteSpace(query))
        {
            return value ?? string.Empty;
        }

        var pattern = Regex.Escape(query);
        return Regex.Replace(
            value,
            "(<[^>]*>)|([^<]+)",
            match =>
            {
                if (match.Groups[1].Success)
                {
                    return match.Value;
                }

                return Regex.Replace(
                    match.Groups[2].Value,
                    pattern,
                    found => "<mark>" + found.Value + "</mark>",
                    RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
            },
            RegexOptions.CultureInvariant);
    }

    public static string Snippet(string? renderedHtml, string? query, int maxText = 240)
    {
        if (string.IsNullOrWhiteSpace(renderedHtml))
        {
            return string.Empty;
        }

        var text = Regex.Replace(renderedHtml, "<[^>]+>", " ");
        text = Regex.Replace(WebUtility.HtmlDecode(text), @"\s+", " ").Trim();
        if (text.Length <= maxText)
        {
            return Highlight(renderedHtml, query);
        }

        var window = Window(text, query, maxText);
        var encoded = WebUtility.HtmlEncode(window);
        var encodedQuery = string.IsNullOrWhiteSpace(query) ? query : WebUtility.HtmlEncode(query);
        return "<p>" + Highlight(encoded, encodedQuery) + "</p>";
    }

    private static string Window(string text, string? query, int maxText)
    {
        var index = string.IsNullOrWhiteSpace(query)
            ? -1
            : text.IndexOf(query, StringComparison.OrdinalIgnoreCase);
        var start = index < 0 ? 0 : Math.Max(0, index - 80);
        var length = Math.Min(text.Length - start, maxText);
        return text.Substring(start, length);
    }
}
