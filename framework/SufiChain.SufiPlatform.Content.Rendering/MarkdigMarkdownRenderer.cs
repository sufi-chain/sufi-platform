using System.Text;
using System.Text.RegularExpressions;
using Markdig;

namespace SufiChain.SufiPlatform.Content.Rendering;

public sealed class MarkdigMarkdownRenderer : IMarkdownRenderer
{
    private static readonly MarkdownPipeline SafePipeline = new MarkdownPipelineBuilder()
        .UseAdvancedExtensions()
        .DisableHtml()
        .Build();

    private static readonly MarkdownPipeline HtmlPipeline = new MarkdownPipelineBuilder()
        .UseAdvancedExtensions()
        .Build();

    private static readonly Regex CalloutFence = new(
        @"^:::(\w+)\s*\n([\s\S]*?)\n:::\s*$",
        RegexOptions.Multiline | RegexOptions.Compiled);

    public string ToHtml(string? markdown, MarkdownRenderOptions? options = null)
    {
        if (string.IsNullOrWhiteSpace(markdown))
        {
            return string.Empty;
        }

        var pipeline = options?.AllowRawHtml == true ? HtmlPipeline : SafePipeline;
        return Render(markdown, pipeline).Trim();
    }

    private static string Render(string markdown, MarkdownPipeline pipeline)
    {
        var matches = CalloutFence.Matches(markdown);
        if (matches.Count == 0)
        {
            return Markdown.ToHtml(markdown, pipeline);
        }

        var builder = new StringBuilder();
        var index = 0;
        foreach (Match match in matches)
        {
            if (match.Index > index)
            {
                builder.Append(Markdown.ToHtml(markdown[index..match.Index], pipeline));
            }

            var kind = NormalizeKind(match.Groups[1].Value);
            var body = match.Groups[2].Value.Trim();
            var bodyHtml = string.IsNullOrWhiteSpace(body)
                ? string.Empty
                : Markdown.ToHtml(body, pipeline).Trim();
            builder.Append("<div class=\"sb-callout sb-callout--");
            builder.Append(kind);
            builder.Append("\" data-sb-callout=\"");
            builder.Append(kind);
            builder.Append("\">\n");
            builder.Append(bodyHtml);
            builder.Append("\n</div>\n");
            index = match.Index + match.Length;
        }

        if (index < markdown.Length)
        {
            builder.Append(Markdown.ToHtml(markdown[index..], pipeline));
        }

        return builder.ToString();
    }

    private static string NormalizeKind(string value)
    {
        return value.Trim().ToLowerInvariant() switch
        {
            "tip" => "tip",
            "warn" or "warning" => "warn",
            "alert" or "danger" or "att" => "alert",
            _ => "note"
        };
    }
}
