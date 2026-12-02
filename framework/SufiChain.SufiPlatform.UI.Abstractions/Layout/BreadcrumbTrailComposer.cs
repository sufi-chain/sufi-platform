namespace SufiChain.SufiPlatform.UI.Layout;

/// <summary>
/// Builds Module / List / {item name}. The last crumb is the current item.
/// Every earlier crumb keeps a URL. Consecutive copies of the same text collapse.
/// </summary>
public static class BreadcrumbTrailComposer
{
    public static IReadOnlyList<BreadcrumbItem> Compose(
        IReadOnlyList<BreadcrumbItem>? menuTrail,
        string? pageTitle,
        IReadOnlyList<BreadcrumbItem>? extra)
    {
        var items = new List<BreadcrumbItem>();
        var extraItems = (extra ?? Array.Empty<BreadcrumbItem>())
            .Where(item => !string.IsNullOrWhiteSpace(item.Text))
            .Select(Clone)
            .ToList();
        var extraTexts = new HashSet<string>(extraItems.Select(item => item.Text.Trim()), StringComparer.Ordinal);

        foreach (var item in menuTrail ?? Array.Empty<BreadcrumbItem>())
        {
            if (string.IsNullOrWhiteSpace(item.Text))
            {
                continue;
            }

            // The page restates this label in the tail, so the menu copy would duplicate it.
            if (extraTexts.Count > 0 && extraTexts.Contains(item.Text.Trim()))
            {
                continue;
            }

            AddDistinct(items, Clone(item));
        }

        foreach (var item in extraItems)
        {
            AddDistinct(items, item);
        }

        // A page title is the list or screen name. It is not appended after a record name.
        if (extraItems.Count == 0 && !string.IsNullOrWhiteSpace(pageTitle))
        {
            AddDistinct(items, new BreadcrumbItem(pageTitle.Trim()));
        }

        EnsureLinks(items);
        return items;
    }

    private static void AddDistinct(List<BreadcrumbItem> items, BreadcrumbItem item)
    {
        if (items.Count > 0 && string.Equals(items[^1].Text.Trim(), item.Text.Trim(), StringComparison.Ordinal))
        {
            if (string.IsNullOrWhiteSpace(items[^1].Url) && !string.IsNullOrWhiteSpace(item.Url))
            {
                items[^1] = item;
            }

            return;
        }

        items.Add(item);
    }

    private static void EnsureLinks(List<BreadcrumbItem> items)
    {
        if (items.Count == 0)
        {
            return;
        }

        string? later = null;
        for (var i = items.Count - 1; i >= 0; i--)
        {
            if (i == items.Count - 1)
            {
                later = items[i].Url;
                items[i] = new BreadcrumbItem(items[i].Text, null, items[i].Icon);
                continue;
            }

            var url = string.IsNullOrWhiteSpace(items[i].Url) ? later : items[i].Url;
            if (!string.IsNullOrWhiteSpace(url))
            {
                later = url;
            }

            items[i] = new BreadcrumbItem(items[i].Text, url, items[i].Icon);
        }

        string? earlier = null;
        for (var i = 0; i < items.Count - 1; i++)
        {
            if (string.IsNullOrWhiteSpace(items[i].Url) && !string.IsNullOrWhiteSpace(earlier))
            {
                items[i] = new BreadcrumbItem(items[i].Text, earlier, items[i].Icon);
            }

            if (!string.IsNullOrWhiteSpace(items[i].Url))
            {
                earlier = items[i].Url;
            }
        }
    }

    private static BreadcrumbItem Clone(BreadcrumbItem item) =>
        new(item.Text.Trim(), item.Url, item.Icon);
}
