using AngleSharp.Dom;
using Volo.Abp.DependencyInjection;

namespace SufiChain.SufiPlatform.SufiCMS.Html;

/// <summary>
/// Assigns stable <c>data-cms-section</c> IDs to top-level sections and <c>data-cms-id</c> to editable
/// text leaves and images. Existing IDs are kept; duplicates (for example after "duplicate section") get new IDs.
/// </summary>
public class CmsHtmlAnnotator : ITransientDependency
{
    private static readonly HashSet<string> TextLeafTags = new(StringComparer.OrdinalIgnoreCase)
    {
        "h1", "h2", "h3", "h4", "h5", "h6", "p", "li", "a", "button", "blockquote",
        "figcaption", "td", "th", "dt", "dd", "label", "small", "span", "strong", "em"
    };

    private static readonly HashSet<string> InlineTags = new(StringComparer.OrdinalIgnoreCase)
    {
        "b", "strong", "i", "em", "a", "br", "span", "small", "code", "mark", "sub", "sup", "u", "s"
    };

    public virtual string Annotate(string? html)
    {
        if (string.IsNullOrWhiteSpace(html))
        {
            return string.Empty;
        }

        var document = CmsHtml.Parse(html);
        CmsHtml.StripScripts(document);
        var sectionIds = new HashSet<string>(StringComparer.Ordinal);
        var elementIds = new HashSet<string>(StringComparer.Ordinal);

        foreach (var section in CmsHtml.TopLevelSections(document).ToList())
        {
            if (CmsHtml.IsBlock(section))
            {
                continue;
            }

            EnsureUniqueId(section, CmsHtml.SectionAttribute, "s-", sectionIds);
            foreach (var element in section.QuerySelectorAll("*").Prepend(section))
            {
                if (IsEditableLeaf(element) && !CmsHtml.IsInsideBlock(element) && !HasEditableAncestor(element, section))
                {
                    EnsureUniqueId(element, CmsHtml.ElementAttribute, "e-", elementIds);
                }
            }
        }

        return CmsHtml.Serialize(document);
    }

    protected virtual bool IsEditableLeaf(IElement element)
    {
        if (string.Equals(element.LocalName, "img", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        if (!TextLeafTags.Contains(element.LocalName))
        {
            return false;
        }

        var hasText = element.ChildNodes.Any(n => n.NodeType == NodeType.Text && !string.IsNullOrWhiteSpace(n.TextContent));
        var onlyInline = element.Children.All(c => InlineTags.Contains(c.LocalName));
        return onlyInline && (hasText || element.Children.Any(c => !string.IsNullOrWhiteSpace(c.TextContent)));
    }

    private static bool HasEditableAncestor(IElement element, IElement section)
    {
        for (var parent = element.ParentElement; parent != null && parent != section.ParentElement; parent = parent.ParentElement)
        {
            if (parent != element && parent.HasAttribute(CmsHtml.ElementAttribute))
            {
                return true;
            }
        }

        return false;
    }

    private static void EnsureUniqueId(IElement element, string attribute, string prefix, HashSet<string> used)
    {
        var current = element.GetAttribute(attribute);
        if (string.IsNullOrWhiteSpace(current) || !used.Add(current))
        {
            string next;
            do
            {
                next = CmsHtml.NewId(prefix);
            }
            while (!used.Add(next));

            element.SetAttribute(attribute, next);
        }
    }
}
