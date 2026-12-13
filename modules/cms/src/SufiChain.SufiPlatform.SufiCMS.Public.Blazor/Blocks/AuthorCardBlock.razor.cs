using Microsoft.AspNetCore.Components;
using SufiChain.SufiPlatform.SufiCMS.Delivery;

namespace SufiChain.SufiPlatform.SufiCMS.Public.Blazor.Blocks;

/// <summary>The current page's author from the Identity user profile (display name only).</summary>
public partial class AuthorCardBlock : CmsBlockComponentBase
{
    [Inject] protected IPublicCmsAppService PublicCms { get; set; } = default!;

    protected CmsAuthorDto? Author { get; private set; }

    protected override async Task OnParametersSetAsync()
    {
        Author = Context.Page?.AuthorUserId is { } authorId ? await PublicCms.GetAuthorAsync(authorId) : null;
    }
}
