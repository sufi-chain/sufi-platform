using Microsoft.AspNetCore.Components;
using SufiChain.SufiPlatform.SufiCMS.Delivery;

namespace SufiChain.SufiPlatform.SufiCMS.Public.Blazor.Blocks;

/// <summary>
/// Post header for post templates: title, date, author, cover and tags of the current page.
/// Attributes: <c>show-title</c>, <c>show-cover</c>.
/// </summary>
public partial class BlogPostBlock : CmsBlockComponentBase
{
    [Inject] protected IPublicCmsAppService PublicCms { get; set; } = default!;

    protected CmsAuthorDto? Author { get; private set; }
    protected bool ShowTitle => BoolAttr("show-title", true);
    protected bool ShowCover => BoolAttr("show-cover", true);

    protected override async Task OnParametersSetAsync()
    {
        Author = Context.Page?.AuthorUserId is { } authorId ? await PublicCms.GetAuthorAsync(authorId) : null;
    }

    protected string TagUrl(string tag) => LocalUrl(CmsUrls.BlogPath) + "?tag=" + Uri.EscapeDataString(tag);
}
