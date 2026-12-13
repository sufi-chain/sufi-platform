using Microsoft.AspNetCore.Components;
using SufiChain.SufiPlatform.Application.Dtos;
using SufiChain.SufiPlatform.SufiCMS.Delivery;

namespace SufiChain.SufiPlatform.SufiCMS.Public.Blazor.Blocks;

/// <summary>
/// Site search over published pages and posts (Persian-aware matching). A plain GET form, so it works without
/// script. Query: <c>?q=</c>, <c>?page=</c>. Attributes: <c>page-size</c> (default 10), <c>placeholder</c>.
/// </summary>
public partial class SearchBlock : CmsBlockComponentBase
{
    [Inject] protected IPublicCmsAppService PublicCms { get; set; } = default!;

    protected string? Query { get; private set; }

    protected string SearchDraft { get; set; } = string.Empty;

    protected Dictionary<string, object> SearchInputAttributes { get; } = new()
    {
        ["name"] = "q",
        ["minlength"] = "2",
        ["maxlength"] = "200",
        ["required"] = "required"
    };

    protected Task OnSearchDraftChanged(string value)
    {
        SearchDraft = value ?? string.Empty;
        return Task.CompletedTask;
    }
    protected PagedResultDto<CmsSearchResultDto> Result { get; private set; } = new();
    protected int PageSize { get; private set; }
    protected int TotalPages => (int)Math.Ceiling(Result.TotalCount / (double)Math.Max(1, PageSize));
    protected string InputId => "cms-search-" + (Context.Page?.VariantId.ToString("N")[..8] ?? "q");

    protected override async Task OnParametersSetAsync()
    {
        PageSize = IntAttr("page-size", 10, 1, 50);
        var query = QueryValue("q");
        Query = query == null ? null : query.Length > 200 ? query[..200] : query;
        SearchDraft = Query ?? string.Empty;
        Result = string.IsNullOrEmpty(Query) || Context.IsPreview
            ? new PagedResultDto<CmsSearchResultDto>()
            : await PublicCms.SearchAsync(new CmsSearchInput
            {
                Query = Query,
                Culture = Culture,
                SkipCount = (CurrentPageNumber - 1) * PageSize,
                MaxResultCount = PageSize
            });
    }

    protected string PageUrl(int page) => WithQuery(("q", Query), ("page", page > 1 ? page.ToString(System.Globalization.CultureInfo.InvariantCulture) : null));
}
