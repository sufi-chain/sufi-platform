using Microsoft.AspNetCore.Components;
using SufiChain.SufiPlatform.SufiCMS.Pages;

namespace SufiChain.SufiPlatform.SufiCMS.Public.Blazor.Blocks;

/// <summary>
/// Tags linking to the filtered blog list; <c>data-weight</c> (1-5) lets the site CSS scale popular tags.
/// Attributes: <c>scope</c> (<c>tag</c> or <c>category</c>), <c>limit</c> (default 30), <c>show-counts</c>.
/// </summary>
public partial class TagCloudBlock : CmsBlockComponentBase
{
    [Inject] protected IPublicCmsTagAppService TagService { get; set; } = default!;

    protected IReadOnlyList<PublicCmsTagDto> Tags { get; private set; } = Array.Empty<PublicCmsTagDto>();
    protected bool ShowCounts => BoolAttr("show-counts", false);
    private int _maxCount = 1;

    protected override async Task OnParametersSetAsync()
    {
        var scope = string.Equals(Attr("scope"), "category", StringComparison.OrdinalIgnoreCase) ? CMSConsts.CategoryTagScope : CMSConsts.TagScope;
        var limit = IntAttr("limit", 30, 1, 200);
        var tags = await TagService.GetListByScopeAsync(scope);
        Tags = tags.OrderByDescending(t => t.LinkCount).Take(limit).OrderBy(t => t.Name, StringComparer.CurrentCultureIgnoreCase).ToList();
        _maxCount = Math.Max(1, Tags.Count == 0 ? 1 : Tags.Max(t => t.LinkCount));
    }

    protected int Weight(int count) => 1 + (int)Math.Round(4.0 * count / _maxCount);

    protected bool IsActive(string tag) => string.Equals(QueryValue("tag"), tag, StringComparison.OrdinalIgnoreCase);

    protected string TagUrl(string tag) => LocalUrl(CmsUrls.BlogPath) + "?tag=" + Uri.EscapeDataString(tag);
}
