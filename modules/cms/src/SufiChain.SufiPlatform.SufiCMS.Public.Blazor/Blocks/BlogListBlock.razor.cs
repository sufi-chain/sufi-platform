using Microsoft.AspNetCore.Components;
using SufiChain.SufiPlatform.Application.Dtos;
using SufiChain.SufiPlatform.SufiCMS.Delivery;

namespace SufiChain.SufiPlatform.SufiCMS.Public.Blazor.Blocks;

/// <summary>
/// Attributes: <c>page-size</c> (1-50, default 10), <c>tag</c> (fixed filter), <c>heading-level</c> (default 2),
/// <c>show-cover</c>. Query: <c>?page=</c> and <c>?tag=</c> when no fixed tag is set.
/// </summary>
public partial class BlogListBlock : CmsBlockComponentBase
{
    [Inject] protected IPublicCmsAppService PublicCms { get; set; } = default!;

    protected PagedResultDto<CmsPostSummaryDto> Result { get; private set; } = new();
    protected string? ActiveTag { get; private set; }
    protected int PageSize { get; private set; }
    protected int HeadingLevel => IntAttr("heading-level", 2, 1, 6);
    protected bool ShowCover => BoolAttr("show-cover", true);
    protected string BlogUrl => LocalUrl(CmsUrls.BlogPath);
    protected int TotalPages => (int)Math.Ceiling(Result.TotalCount / (double)Math.Max(1, PageSize));

    protected override async Task OnParametersSetAsync()
    {
        PageSize = IntAttr("page-size", 10, 1, 50);
        var fixedTag = Attr("tag");
        ActiveTag = fixedTag == null ? QueryValue("tag") : null;
        Result = await PublicCms.GetPostsAsync(new GetPublishedPostsInput
        {
            Culture = Culture,
            Tag = fixedTag ?? ActiveTag,
            SkipCount = (CurrentPageNumber - 1) * PageSize,
            MaxResultCount = PageSize
        });
    }

    protected string PageUrl(int page) => WithQuery(("tag", ActiveTag), ("page", page > 1 ? page.ToString(System.Globalization.CultureInfo.InvariantCulture) : null));
}
