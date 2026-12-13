using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Localization;
using SufiChain.SufiPlatform.SufiCMS.Blocks;
using SufiChain.SufiPlatform.SufiCMS.Delivery;
using SufiChain.SufiPlatform.SufiCMS.Localization;

namespace SufiChain.SufiPlatform.SufiCMS.Public.Blazor.Rendering;

/// <summary>
/// Writes composed page segments: HTML runs as raw markup and blocks as their registered components.
/// Interactive blocks become islands (Interactive Server) inside the static page.
/// </summary>
public class CmsSegmentsView : ComponentBase
{
    [Parameter, EditorRequired] public IReadOnlyList<CmsHtmlSegment> Segments { get; set; } = Array.Empty<CmsHtmlSegment>();

    [CascadingParameter] public CmsBlockRenderContext? Context { get; set; }

    [CascadingParameter] public HttpContext? HttpContext { get; set; }

    [Inject] protected ICmsBlockRegistry BlockRegistry { get; set; } = default!;

    [Inject] protected IStringLocalizer<SufiCMSResource> L { get; set; } = default!;

    protected override void BuildRenderTree(RenderTreeBuilder builder)
    {
        var context = Context ?? new CmsBlockRenderContext();
        foreach (var segment in Segments)
        {
            if (segment.Html != null)
            {
                builder.AddMarkupContent(0, CmsEditorTips.ForVisitor(segment.Html, context.IsPreview));
                continue;
            }

            if (segment.Block != null)
            {
                RenderBlock(builder, segment.Block, context);
            }
        }
    }

    protected virtual void RenderBlock(RenderTreeBuilder builder, CmsBlockReferenceDto block, CmsBlockRenderContext context)
    {
        var descriptor = BlockRegistry.Find(block.Name);
        if (descriptor?.ComponentType == null)
        {
            if (context.IsPreview)
            {
                var isSlot = string.Equals(block.Name, CmsBlockNames.PageContent, StringComparison.OrdinalIgnoreCase);
                builder.OpenElement(1, "div");
                builder.AddAttribute(2, isSlot ? "data-cms-slot" : "data-cms-block-missing", block.Name);
                builder.AddAttribute(3, "role", "note");
                builder.AddContent(4, isSlot ? L["Block:PageContentSlot"].Value : L["Block:Missing", block.Name].Value);
                builder.CloseElement();
            }

            return;
        }

        var attributes = new Dictionary<string, string>(block.Attributes, StringComparer.OrdinalIgnoreCase);
        var inlinePreview = context.IsPreview && IsFormBlock(block.Name);
        builder.OpenRegion(10);
        if (descriptor.IsInteractive && !inlinePreview)
        {
            builder.OpenElement(8, "div");
            builder.AddAttribute(9, "data-cms-island", block.Name);
        }

        builder.OpenComponent(0, descriptor.ComponentType);
        builder.AddComponentParameter(1, CmsBlockComponentParameters.Attributes, attributes);
        if (descriptor.IsInteractive && !inlinePreview)
        {
            builder.AddComponentParameter(2, CmsBlockComponentParameters.Context, context.ForIsland());
            builder.AddComponentRenderMode(RenderMode.InteractiveServer);
            if (HttpContext != null)
            {
                HttpContext.Items[CmsDeliveryConsts.NoOutputCacheItemKey] = true;
            }
        }
        else
        {
            builder.AddComponentParameter(2, CmsBlockComponentParameters.Context, context);
        }

        builder.CloseComponent();
        if (descriptor.IsInteractive && !inlinePreview)
        {
            builder.CloseElement();
        }

        builder.CloseRegion();
    }

    /// <summary>
    /// A form block in the editor preview renders with the page. A nested interactive island
    /// stays empty in the draft iframe, so the preview would show the section and no form.
    /// </summary>
    private static bool IsFormBlock(string? name) =>
        string.Equals(name, CmsBlockNames.Form, StringComparison.OrdinalIgnoreCase)
        || string.Equals(name, "SufiCMS.Form", StringComparison.OrdinalIgnoreCase);
}
