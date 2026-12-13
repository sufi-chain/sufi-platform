using Microsoft.AspNetCore.Components;
using SufiChain.SufiPlatform.SufiCMS.Blocks;
using SufiChain.SufiPlatform.SufiCMS.Delivery;
using SufiChain.SufiPlatform.SufiCMS.Public.Blazor.Rendering;

namespace SufiChain.SufiPlatform.SufiCMS.Public.Blazor.Blocks;

/// <summary>
/// Embeds a published partial (attribute <c>id</c>). Nesting stops at <see cref="MaxDepth"/> so partials that
/// include each other cannot recurse.
/// </summary>
public partial class PartialBlock : CmsBlockComponentBase
{
    public const string DepthCascadeName = "SufiCMS.PartialDepth";
    public const int MaxDepth = 3;

    [CascadingParameter(Name = DepthCascadeName)] public int Depth { get; set; }

    [Inject] protected IPublicCmsAppService PublicCms { get; set; } = default!;
    [Inject] protected CmsPageComposer Composer { get; set; } = default!;

    protected IReadOnlyList<CmsHtmlSegment> Segments { get; private set; } = Array.Empty<CmsHtmlSegment>();

    protected override async Task OnParametersSetAsync()
    {
        Segments = Array.Empty<CmsHtmlSegment>();
        if (Depth >= MaxDepth || !Guid.TryParse(Attr("id"), out var partialId) || partialId == Context.Page?.Id)
        {
            return;
        }

        var partial = await PublicCms.GetPageByIdAsync(partialId, Culture);
        if (partial?.Kind == PageKind.Partial)
        {
            Segments = Composer.Compose(partial);
        }
    }
}
