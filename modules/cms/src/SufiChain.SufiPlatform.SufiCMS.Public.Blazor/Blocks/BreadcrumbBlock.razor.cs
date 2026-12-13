namespace SufiChain.SufiPlatform.SufiCMS.Public.Blazor.Blocks;

/// <summary>Home, the blog for posts, then the current page; matches the JSON-LD breadcrumb.</summary>
public partial class BreadcrumbBlock : CmsBlockComponentBase
{
    protected IReadOnlyList<(string Title, string Url)> Crumbs { get; private set; } = Array.Empty<(string, string)>();

    protected override void OnParametersSet()
    {
        var page = Context.Page;
        var home = LocalUrl("/");
        if (page == null || string.Equals(page.Url, home, StringComparison.OrdinalIgnoreCase))
        {
            Crumbs = Array.Empty<(string, string)>();
            return;
        }

        var crumbs = new List<(string Title, string Url)> { (L["Public:Home"].Value, home) };
        if (page.Kind == PageKind.Post)
        {
            crumbs.Add((L["Public:Blog:Title"].Value, LocalUrl(CmsUrls.BlogPath)));
        }

        crumbs.Add((page.Title, page.Url));
        Crumbs = crumbs;
    }
}
