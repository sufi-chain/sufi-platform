using AngleSharp.Dom;
using Volo.Abp;
using Volo.Abp.DependencyInjection;

namespace SufiChain.SufiPlatform.SufiCMS.Html;

public class CmsSectionOutlineItem
{
    public string SectionId { get; set; } = string.Empty;
    public string Tag { get; set; } = string.Empty;
    public string? Heading { get; set; }
    public string? CssClass { get; set; }
    public int Length { get; set; }
    public List<string> Blocks { get; set; } = new();
}

/// <summary>
/// Section- and element-level edits on annotated page HTML. All edits keep other sections untouched.
/// </summary>
public class CmsSectionEditor : ITransientDependency
{
    private static readonly HashSet<string> AllowedInlineTags = new(StringComparer.OrdinalIgnoreCase)
    {
        "b", "strong", "i", "em", "a", "br"
    };

    protected CmsHtmlAnnotator Annotator { get; }

    public CmsSectionEditor(CmsHtmlAnnotator annotator)
    {
        Annotator = annotator;
    }

    public virtual List<CmsSectionOutlineItem> GetOutline(string? html)
    {
        var document = CmsHtml.Parse(html);
        return CmsHtml.TopLevelSections(document)
            .Where(section => section.HasAttribute(CmsHtml.SectionAttribute))
            .Select(section => new CmsSectionOutlineItem
            {
                SectionId = section.GetAttribute(CmsHtml.SectionAttribute)!,
                Tag = section.LocalName,
                Heading = section.QuerySelector("h1,h2,h3")?.TextContent.Trim(),
                CssClass = section.GetAttribute("class"),
                Length = CmsHtml.Materialize(document, section.OuterHtml).Length,
                Blocks = section.QuerySelectorAll(CmsBlockNames.TagName)
                    .Select(b => b.GetAttribute(CmsBlockNames.NameAttribute) ?? string.Empty)
                    .Where(n => n.Length > 0)
                    .ToList()
            })
            .ToList();
    }

    public virtual string? GetSection(string? html, string sectionId)
    {
        var document = CmsHtml.Parse(html);
        var section = FindSection(document, sectionId);
        return section == null ? null : CmsHtml.Materialize(document, section.OuterHtml);
    }

    public virtual string ReplaceSection(string? html, string sectionId, string newSectionHtml)
    {
        var document = CmsHtml.Parse(html);
        var section = FindSection(document, sectionId) ?? throw SectionNotFound(sectionId);
        var fragment = CmsHtml.Parse(newSectionHtml);
        CmsHtml.MergeShield(document, fragment);
        var replacement = SingleSection(fragment);
        replacement.SetAttribute(CmsHtml.SectionAttribute, sectionId);
        section.Replace(document.Import(replacement, true));
        return Annotator.Annotate(CmsHtml.Serialize(document));
    }

    public virtual string InsertSection(string? html, string? afterSectionId, string newSectionHtml)
    {
        var document = CmsHtml.Parse(html);
        var fragment = CmsHtml.Parse(newSectionHtml);
        CmsHtml.MergeShield(document, fragment);
        var nodes = fragment.Body!.ChildNodes.ToList();
        var anchor = afterSectionId == null ? null : FindSection(document, afterSectionId) ?? throw SectionNotFound(afterSectionId);

        INode? reference = anchor?.NextSibling;
        foreach (var node in nodes)
        {
            var imported = document.Import(node, true);
            if (anchor == null)
            {
                document.Body!.AppendChild(imported);
            }
            else if (reference == null)
            {
                document.Body!.AppendChild(imported);
            }
            else
            {
                document.Body!.InsertBefore(imported, reference);
            }
        }

        return Annotator.Annotate(CmsHtml.Serialize(document));
    }

    public virtual string ApplySectionAction(string? html, string sectionId, CmsSectionActionType action, string? templateHtml = null)
    {
        if (action == CmsSectionActionType.InsertFromTemplate)
        {
            return InsertSection(html, sectionId, Check.NotNullOrWhiteSpace(templateHtml, nameof(templateHtml)));
        }

        var document = CmsHtml.Parse(html);
        var section = FindSection(document, sectionId) ?? throw SectionNotFound(sectionId);
        switch (action)
        {
            case CmsSectionActionType.MoveUp:
                var previous = section.PreviousElementSibling;
                if (previous != null)
                {
                    section.Parent!.InsertBefore(section, previous);
                }
                break;
            case CmsSectionActionType.MoveDown:
                var next = section.NextElementSibling;
                if (next != null)
                {
                    section.Parent!.InsertBefore(next, section);
                }
                break;
            case CmsSectionActionType.Duplicate:
                var copy = (IElement)section.Clone(true);
                copy.RemoveAttribute(CmsHtml.SectionAttribute);
                foreach (var element in copy.QuerySelectorAll("[" + CmsHtml.ElementAttribute + "]"))
                {
                    element.RemoveAttribute(CmsHtml.ElementAttribute);
                }
                section.After(copy);
                break;
            case CmsSectionActionType.Delete:
                section.Remove();
                break;
        }

        return Annotator.Annotate(CmsHtml.Serialize(document));
    }

    /// <summary>Replaces the inner HTML of one editable element; its attributes and classes are kept.</summary>
    public virtual string PatchElement(string? html, string elementId, string innerHtml)
    {
        var document = CmsHtml.Parse(html);
        var element = FindElement(document, elementId);
        element.InnerHtml = SanitizeInline(innerHtml);
        return CmsHtml.Serialize(document);
    }

    public virtual string PatchImage(string? html, string elementId, string? src, string? alt)
    {
        var document = CmsHtml.Parse(html);
        var element = FindElement(document, elementId);
        if (!string.Equals(element.LocalName, "img", StringComparison.OrdinalIgnoreCase))
        {
            throw new BusinessException(CMSErrorCodes.ElementNotFound).WithData("ElementId", elementId);
        }

        if (!string.IsNullOrWhiteSpace(src))
        {
            element.SetAttribute("src", src);
            element.RemoveAttribute("srcset");
        }

        if (alt != null)
        {
            element.SetAttribute("alt", alt);
        }

        return CmsHtml.Serialize(document);
    }

    protected virtual IElement? FindSection(AngleSharp.Html.Dom.IHtmlDocument document, string sectionId)
    {
        return CmsHtml.TopLevelSections(document)
            .FirstOrDefault(e => string.Equals(e.GetAttribute(CmsHtml.SectionAttribute), sectionId, StringComparison.Ordinal));
    }

    protected virtual IElement FindElement(AngleSharp.Html.Dom.IHtmlDocument document, string elementId)
    {
        return document.QuerySelectorAll("[" + CmsHtml.ElementAttribute + "]")
                   .FirstOrDefault(e => string.Equals(e.GetAttribute(CmsHtml.ElementAttribute), elementId, StringComparison.Ordinal))
               ?? throw new BusinessException(CMSErrorCodes.ElementNotFound).WithData("ElementId", elementId);
    }

    protected virtual IElement SingleSection(AngleSharp.Html.Dom.IHtmlDocument fragment)
    {
        var elements = fragment.Body!.Children.ToList();
        if (elements.Count == 1)
        {
            return elements[0];
        }

        var wrapper = fragment.CreateElement("section");
        foreach (var node in fragment.Body.ChildNodes.ToList())
        {
            wrapper.AppendChild(node);
        }

        return wrapper;
    }

    /// <summary>Inline edits may only contain bold, italic, links and line breaks.</summary>
    protected virtual string SanitizeInline(string innerHtml)
    {
        var document = CmsHtml.Parse(innerHtml);
        foreach (var element in document.Body!.QuerySelectorAll("*").Reverse().ToList())
        {
            if (!AllowedInlineTags.Contains(element.LocalName))
            {
                var parent = element.Parent!;
                foreach (var child in element.ChildNodes.ToList())
                {
                    parent.InsertBefore(child, element);
                }

                element.Remove();
                continue;
            }

            foreach (var attribute in element.Attributes.ToList())
            {
                var keep = string.Equals(element.LocalName, "a", StringComparison.OrdinalIgnoreCase)
                           && (attribute.Name == "href" || attribute.Name == "target" || attribute.Name == "rel")
                           && !attribute.Value.TrimStart().StartsWith("javascript:", StringComparison.OrdinalIgnoreCase);
                if (!keep)
                {
                    element.RemoveAttribute(attribute.Name);
                }
            }
        }

        return CmsHtml.Materialize(document, document.Body.InnerHtml);
    }

    private static BusinessException SectionNotFound(string sectionId)
    {
        var exception = new BusinessException(CMSErrorCodes.SectionNotFound);
        exception.WithData("SectionId", sectionId);
        return exception;
    }
}
