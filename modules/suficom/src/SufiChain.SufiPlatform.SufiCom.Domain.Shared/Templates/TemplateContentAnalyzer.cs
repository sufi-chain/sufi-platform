using System.Text.RegularExpressions;

namespace SufiChain.SufiPlatform.SufiCom.Templates;

/// <summary>
/// Detects template content format and extracts Scriban tokens.
/// </summary>
public static class TemplateContentAnalyzer
{
    private static readonly Regex HtmlTagPattern = new(
        @"<(html|body|table|div|p|span|td|tr|thead|tbody|h[1-6]|a|img|style)\b",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    private static readonly Regex ScribanTokenPattern = new(
        @"\{\{[^}]+\}\}",
        RegexOptions.Compiled);

    private static readonly Regex LegacyBracePattern = new(
        @"(?<!\{)\{([A-Za-z_][A-Za-z0-9_]*)\}(?!\})",
        RegexOptions.Compiled);

    public static TemplateContentFormat DetectFormat(string? content, MessageChannel channel)
    {
        if (string.IsNullOrWhiteSpace(content))
        {
            return TemplateContentFormat.PlainText;
        }

        var hasHtml = HtmlTagPattern.IsMatch(content);
        var hasScriban = ScribanTokenPattern.IsMatch(content) || LegacyBracePattern.IsMatch(content);

        if (channel == MessageChannel.Email && hasHtml)
        {
            return TemplateContentFormat.Html;
        }

        if (hasScriban)
        {
            return hasHtml ? TemplateContentFormat.Html : TemplateContentFormat.Scriban;
        }

        return TemplateContentFormat.PlainText;
    }

    public static IReadOnlyList<string> ExtractScribanTokens(string? content)
    {
        if (string.IsNullOrWhiteSpace(content))
        {
            return Array.Empty<string>();
        }

        var tokens = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (Match match in ScribanTokenPattern.Matches(content))
        {
            var inner = match.Value.Trim('{', ' ', '}').Trim();
            if (inner.StartsWith("model.", StringComparison.OrdinalIgnoreCase))
            {
                inner = inner.Substring(6).Trim();
            }

            var key = inner.Split(new[] { ' ', '.', '|' }, StringSplitOptions.RemoveEmptyEntries).FirstOrDefault();
            if (!string.IsNullOrWhiteSpace(key) && !key.Equals("L", StringComparison.OrdinalIgnoreCase))
            {
                tokens.Add(key);
            }
        }

        foreach (Match match in LegacyBracePattern.Matches(content))
        {
            tokens.Add(match.Groups[1].Value);
        }

        return tokens.OrderBy(x => x, StringComparer.OrdinalIgnoreCase).ToList();
    }

    public static string NormalizeLegacySyntax(string? content)
    {
        if (string.IsNullOrEmpty(content))
        {
            return string.Empty;
        }

        return LegacyBracePattern.Replace(content, match => $"{{{{ {match.Groups[1].Value} }}}}");
    }
}
