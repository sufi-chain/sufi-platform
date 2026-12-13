using System.Runtime.CompilerServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using AngleSharp.Dom;
using AngleSharp.Html.Dom;
using AngleSharp.Html.Parser;

namespace SufiChain.SufiPlatform.SufiCMS.Html;

/// <summary>
/// Shared HTML helpers for CMS page markup (parsing, block tags, hashing).
/// </summary>
public static class CmsHtml
{
    public const string SectionAttribute = "data-cms-section";
    public const string ElementAttribute = "data-cms-id";

    private static readonly Regex SelfClosingBlock = new(
        @"<cms-block\b([^>]*?)\s*/>",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    private static readonly Regex MediaReference = new(
        @"/cms/media/(?<id>[0-9a-fA-F]{8}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{12})",
        RegexOptions.Compiled);

    private static readonly Regex EditorIdAttribute = new(
        @"\s" + ElementAttribute + @"=""[^""]*""",
        RegexOptions.Compiled);

    private static readonly ConditionalWeakTable<IHtmlDocument, CmsInlineDataUriShield> Shields = new();

    /// <summary>Removes editor-only element IDs from output HTML; section IDs stay for analytics.</summary>
    public static string StripEditorIds(string? html)
    {
        return string.IsNullOrEmpty(html) ? string.Empty : EditorIdAttribute.Replace(html, string.Empty);
    }

    /// <summary>Page HTML never carries scripts: removes script elements, <c>on*</c> handlers and <c>javascript:</c> URLs.</summary>
    public static void StripScripts(IHtmlDocument document)
    {
        foreach (var script in document.QuerySelectorAll("script").ToList())
        {
            script.Remove();
        }

        foreach (var element in document.Body?.QuerySelectorAll("*") ?? Enumerable.Empty<IElement>())
        {
            foreach (var attribute in element.Attributes.ToList())
            {
                var isHandler = attribute.Name.StartsWith("on", StringComparison.OrdinalIgnoreCase);
                var isScriptUrl = (attribute.Name is "href" or "src" or "action" or "formaction" or "xlink:href")
                                  && attribute.Value.TrimStart().StartsWith("javascript:", StringComparison.OrdinalIgnoreCase);
                if (isHandler || isScriptUrl)
                {
                    element.RemoveAttribute(attribute.Name);
                }
            }
        }
    }

    /// <summary>HTML parsers treat <c>&lt;cms-block /&gt;</c> as an open tag; expand it first.</summary>
    public static string NormalizeBlocks(string? html)
    {
        return string.IsNullOrEmpty(html)
            ? string.Empty
            : SelfClosingBlock.Replace(html, "<cms-block$1></cms-block>");
    }

    public static IHtmlDocument Parse(string? html)
    {
        var shielded = CmsInlineDataUris.Shield(html);
        var parser = new HtmlParser();
        var document = parser.ParseDocument("<!DOCTYPE html><html><head></head><body></body></html>");
        document.Body!.InnerHtml = NormalizeBlocks(shielded.Html);
        if (shielded.Count > 0)
        {
            Shields.Add(document, shielded);
        }

        return document;
    }

    public static string Serialize(IHtmlDocument document) => Materialize(document, document.Body?.InnerHtml ?? string.Empty);

    /// <summary>Puts shielded data URIs back into a fragment taken from <paramref name="document"/>.</summary>
    public static string Materialize(IHtmlDocument document, string? html)
    {
        if (string.IsNullOrEmpty(html))
        {
            return string.Empty;
        }

        return Shields.TryGetValue(document, out var shield) ? shield.Restore(html) : html;
    }

    /// <summary>
    /// Copies the source document's shielded data URIs onto <paramref name="host"/> and rewrites
    /// source tokens before <c>Import</c>. Placeholders are not in the host table until this runs.
    /// </summary>
    public static void MergeShield(IHtmlDocument host, IHtmlDocument source)
    {
        if (source.Body == null
            || !Shields.TryGetValue(source, out var sourceShield)
            || sourceShield.Count == 0)
        {
            return;
        }

        if (!Shields.TryGetValue(host, out var hostShield))
        {
            hostShield = CmsInlineDataUriShield.Create(sourceShield.Count);
            Shields.Add(host, hostShield);
        }

        var sourceTokens = new string[sourceShield.Count];
        var hostTokens = new string[sourceShield.Count];
        for (var i = 0; i < sourceShield.Count; i++)
        {
            sourceTokens[i] = sourceShield.Token(i);
            hostTokens[i] = hostShield.Add(sourceShield.ValueAt(i));
        }

        RewriteTokens(source.Body, sourceTokens, hostTokens);
    }

    private static void RewriteTokens(INode node, string[] sourceTokens, string[] hostTokens)
    {
        switch (node)
        {
            case IElement element:
                foreach (var attribute in element.Attributes.ToList())
                {
                    var updated = ReplaceTokens(attribute.Value, sourceTokens, hostTokens);
                    if (!string.Equals(updated, attribute.Value, StringComparison.Ordinal))
                    {
                        element.SetAttribute(attribute.Name, updated);
                    }
                }

                break;
            case ICharacterData data:
                var text = ReplaceTokens(data.Data, sourceTokens, hostTokens);
                if (!string.Equals(text, data.Data, StringComparison.Ordinal))
                {
                    data.Data = text;
                }

                break;
        }

        foreach (var child in node.ChildNodes.ToList())
        {
            RewriteTokens(child, sourceTokens, hostTokens);
        }
    }

    private static string ReplaceTokens(string? value, string[] sourceTokens, string[] hostTokens)
    {
        if (string.IsNullOrEmpty(value) || value.IndexOf("https://cms.invalid/inline/", StringComparison.Ordinal) < 0)
        {
            return value ?? string.Empty;
        }

        for (var i = sourceTokens.Length - 1; i >= 0; i--)
        {
            value = value.Replace(sourceTokens[i], hostTokens[i], StringComparison.Ordinal);
        }

        return value;
    }

    public static IEnumerable<IElement> TopLevelSections(IHtmlDocument document)
    {
        return document.Body?.Children ?? Enumerable.Empty<IElement>();
    }

    public static bool IsBlock(IElement element)
    {
        return string.Equals(element.LocalName, CmsBlockNames.TagName, StringComparison.OrdinalIgnoreCase);
    }

    public static bool IsInsideBlock(IElement element)
    {
        for (var parent = element.ParentElement; parent != null; parent = parent.ParentElement)
        {
            if (IsBlock(parent))
            {
                return true;
            }
        }

        return false;
    }

    public static IReadOnlyList<Guid> ExtractMediaIds(params string?[] sources)
    {
        var ids = new HashSet<Guid>();
        foreach (var source in sources)
        {
            if (string.IsNullOrEmpty(source))
            {
                continue;
            }

            foreach (Match match in MediaReference.Matches(source))
            {
                if (Guid.TryParse(match.Groups["id"].Value, out var id))
                {
                    ids.Add(id);
                }
            }
        }

        return ids.ToList();
    }

    public static string Hash(params string?[] parts)
    {
        using var sha = SHA256.Create();
        var bytes = Encoding.UTF8.GetBytes(string.Join("\u0001", parts.Select(p => p ?? string.Empty)));
        return Convert.ToHexString(sha.ComputeHash(bytes)).ToLowerInvariant();
    }

    public static string NewId(string prefix) => prefix + Guid.NewGuid().ToString("N")[..8];

    /// <summary>Plain text of the markup, used for search and excerpts.</summary>
    public static string ToPlainText(string? html)
    {
        if (string.IsNullOrWhiteSpace(html))
        {
            return string.Empty;
        }

        var document = Parse(html);
        foreach (var block in document.QuerySelectorAll(CmsBlockNames.TagName).ToList())
        {
            block.Remove();
        }

        var text = document.Body?.TextContent ?? string.Empty;
        return Regex.Replace(text, @"\s+", " ").Trim();
    }
}
