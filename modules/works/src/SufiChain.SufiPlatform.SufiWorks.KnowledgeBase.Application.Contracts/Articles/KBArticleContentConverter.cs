using System.Net;
using System.Text.RegularExpressions;
using SufiChain.SufiPlatform.Content.Rendering;
using SufiChain.SufiPlatform.SufiWorks.KnowledgeBase;
using Volo.Abp.DependencyInjection;

namespace SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Articles;

public class KBArticleContentConverter : ITransientDependency
{
    private readonly IMarkdownRenderer _markdownRenderer;
    private readonly IHtmlSanitizer _htmlSanitizer;

    public KBArticleContentConverter()
        : this(new MarkdigMarkdownRenderer(), new HtmlSanitizerService())
    {
    }

    public KBArticleContentConverter(IMarkdownRenderer markdownRenderer, IHtmlSanitizer htmlSanitizer)
    {
        _markdownRenderer = markdownRenderer;
        _htmlSanitizer = htmlSanitizer;
    }

    /// <summary>
    /// Public pages hide the AI-context section and the repeated body title. The editor preview keeps
    /// <see cref="RenderForDisplay(string)"/>. The RAG index uses the original markdown.
    /// </summary>
    public bool HideAiContextSection { get; set; } = true;

    public virtual string RenderForDisplay(string markdown)
    {
        var html = _markdownRenderer.ToHtml(markdown);
        return _htmlSanitizer.Sanitize(html, HtmlSanitizerPolicies.KnowledgeBasePublic);
    }

    public virtual string RenderForReaders(string? markdown, bool? hideAiContextSection = null)
    {
        var prepared = KbPublicHtml.UnescapeOnceIfEncodedHtml(
            KbPublicArticleText.ForReaders(markdown, hideAiContextSection ?? HideAiContextSection));
        var html = KbPublicHtml.IsHtml(prepared) ? prepared : _markdownRenderer.ToHtml(prepared);
        html = _htmlSanitizer.Sanitize(html, HtmlSanitizerPolicies.KnowledgeBasePublic);
        return KbPublicArticleText.AssignHeadingIds(html, KbPublicArticleText.ExtractHeadings(prepared));
    }

    public virtual IReadOnlyList<KbPublicHeading> GetReaderHeadings(string? markdown, bool? hideAiContextSection = null)
    {
        var prepared = KbPublicHtml.UnescapeOnceIfEncodedHtml(
            KbPublicArticleText.ForReaders(markdown, hideAiContextSection ?? HideAiContextSection));
        return KbPublicArticleText.ExtractHeadings(prepared);
    }

    public virtual string ConvertHtmlToMarkdown(string markup)
    {
        if (string.IsNullOrWhiteSpace(markup))
        {
            return string.Empty;
        }

        var normalized = markup.Replace("\r\n", "\n");
        normalized = Regex.Replace(normalized, @"<h1>(.*?)</h1>", "# $1\n\n", RegexOptions.IgnoreCase | RegexOptions.Singleline);
        normalized = Regex.Replace(normalized, @"<h2>(.*?)</h2>", "## $1\n\n", RegexOptions.IgnoreCase | RegexOptions.Singleline);
        normalized = Regex.Replace(normalized, @"<h3>(.*?)</h3>", "### $1\n\n", RegexOptions.IgnoreCase | RegexOptions.Singleline);
        normalized = Regex.Replace(normalized, @"<li>(.*?)</li>", "- $1\n", RegexOptions.IgnoreCase | RegexOptions.Singleline);
        normalized = Regex.Replace(normalized, @"</?(ul|ol|p|div|section|article)>", "\n", RegexOptions.IgnoreCase);
        normalized = Regex.Replace(normalized, @"<br\s*/?>", "\n", RegexOptions.IgnoreCase);
        normalized = Regex.Replace(normalized, @"<strong>(.*?)</strong>", "**$1**", RegexOptions.IgnoreCase | RegexOptions.Singleline);
        normalized = Regex.Replace(normalized, @"<em>(.*?)</em>", "*$1*", RegexOptions.IgnoreCase | RegexOptions.Singleline);
        normalized = Regex.Replace(normalized, @"<code>(.*?)</code>", "`$1`", RegexOptions.IgnoreCase | RegexOptions.Singleline);
        normalized = Regex.Replace(normalized, @"<pre>\s*<code>(.*?)</code>\s*</pre>", "```\n$1\n```\n", RegexOptions.IgnoreCase | RegexOptions.Singleline);
        normalized = Regex.Replace(normalized, "<.*?>", string.Empty, RegexOptions.Singleline);
        normalized = WebUtility.HtmlDecode(normalized);
        normalized = Regex.Replace(normalized, @"\n{3,}", "\n\n");
        return normalized.Trim();
    }
}
