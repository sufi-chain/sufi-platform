namespace SufiChain.SufiPlatform.UI.Layout;

/// <summary>
/// Page-owned tail of the breadcrumb. The layout appends these after the menu trail
/// and makes the last one the current item. A page sets this once when the record loads.
/// </summary>
public interface IPageTrail
{
    /// <summary>
    /// Crumbs after the menu trail. The last item is the record's own name.
    /// Null leaves the menu trail and, when it differs, the page title.
    /// </summary>
    IReadOnlyList<BreadcrumbItem>? ExtraCrumbs { get; set; }
}
