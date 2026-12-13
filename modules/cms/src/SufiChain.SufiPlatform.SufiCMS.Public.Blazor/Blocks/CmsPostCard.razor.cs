using Microsoft.AspNetCore.Components;
using SufiChain.SufiPlatform.SufiCMS.Delivery;

namespace SufiChain.SufiPlatform.SufiCMS.Public.Blazor.Blocks;

public partial class CmsPostCard : ComponentBase
{
    [Parameter, EditorRequired] public CmsPostSummaryDto Post { get; set; } = default!;
    [Parameter] public string BlogUrl { get; set; } = CmsUrls.BlogPath;
    [Parameter] public int HeadingLevel { get; set; } = 2;
    [Parameter] public bool ShowCover { get; set; } = true;
    [Parameter] public bool ShowTags { get; set; } = true;
    [Parameter] public string FormattedDate { get; set; } = string.Empty;

    protected string IsoDate => Post.PublishedAt?.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture) ?? string.Empty;

    protected string TagUrl(string tag) => BlogUrl + "?tag=" + Uri.EscapeDataString(tag);
}
