using Microsoft.AspNetCore.Components;
using SufiChain.SufiPlatform.SufiCMS.Delivery;

namespace SufiChain.SufiPlatform.SufiCMS.Public.Blazor.Blocks;

/// <summary>
/// Posts sharing the current page's first tag, falling back to the latest posts.
/// Attributes: <c>count</c> (1-12, default 3), <c>title</c>, <c>heading-level</c> (default 2).
/// </summary>
public partial class BlogRelatedBlock : CmsBlockComponentBase
{
    [Inject] protected IPublicCmsAppService PublicCms { get; set; } = default!;

    protected IReadOnlyList<CmsPostSummaryDto> Posts { get; private set; } = Array.Empty<CmsPostSummaryDto>();
    protected int HeadingLevel => IntAttr("heading-level", 2, 1, 5);
    protected string HeadingId => "cms-related-" + (Context.Page?.Id.ToString("N")[..8] ?? "list");

    protected override async Task OnParametersSetAsync()
    {
        var count = IntAttr("count", 3, 1, 12);
        var tag = Context.Page?.Tags.FirstOrDefault();
        var input = new GetPublishedPostsInput { Culture = Culture, Tag = tag, ExcludePageId = Context.Page?.Id, MaxResultCount = count };
        var result = await PublicCms.GetPostsAsync(input);
        if (result.Items.Count == 0 && tag != null)
        {
            input.Tag = null;
            result = await PublicCms.GetPostsAsync(input);
        }

        Posts = result.Items;
    }
}
