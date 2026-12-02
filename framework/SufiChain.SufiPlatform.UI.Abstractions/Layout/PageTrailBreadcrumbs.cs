namespace SufiChain.SufiPlatform.UI.Layout;

public static class PageTrailBreadcrumbs
{
    /// <summary>The record name becomes the last crumb. Earlier menu crumbs stay links.</summary>
    public static void SetEntity(this IPageTrail? trail, string? name, string? url = null)
    {
        if (trail == null)
        {
            return;
        }

        trail.ExtraCrumbs = string.IsNullOrWhiteSpace(name)
            ? null
            : [new BreadcrumbItem(name.Trim(), url)];
    }

    public static void SetTail(this IPageTrail? trail, params BreadcrumbItem[] items)
    {
        if (trail == null)
        {
            return;
        }

        var kept = items.Where(item => !string.IsNullOrWhiteSpace(item.Text)).ToArray();
        trail.ExtraCrumbs = kept.Length == 0 ? null : kept;
    }
}
