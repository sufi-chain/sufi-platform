using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.Extensions.Logging;
using SufiChain.SufiPlatform.Menus.Menus;
using SufiChain.SufiPlatform.SufiCMS;
using SufiChain.SufiPlatform.SufiCMS.Delivery;
using Volo.Abp.Localization;

namespace SufiChain.SufiPlatform.SufiCMS.Public.Blazor.Blocks;

/// <summary>
/// Attributes: <c>name</c> (a Menus-module menu in the SufiCMS context). Without it, the block
/// renders the site navigation menu (the public Default menu until one is chosen), then pages
/// marked "show in navigation". <c>label</c> is the accessible name.
/// </summary>
public partial class MenuBlock : CmsBlockComponentBase
{
    public const string StylePath = CmsPublicChrome.NavStylesheetPath;

    [Inject] protected IPublicCmsAppService PublicCms { get; set; } = default!;
    [Inject] protected IPublicMenuAppService PublicMenus { get; set; } = default!;
    [Inject] protected new ILogger<MenuBlock> Logger { get; set; } = default!;
    [Inject] protected NavigationManager NavigationManager { get; set; } = default!;

    protected IReadOnlyList<MenuLink> Items { get; private set; } = Array.Empty<MenuLink>();

    private HashSet<string> _publishedOptionalPages = new(StringComparer.OrdinalIgnoreCase);

    protected override async Task OnParametersSetAsync()
    {
        _publishedOptionalPages = await LoadPublishedOptionalPagesAsync();
        var name = Attr("name");
        if (name != null)
        {
            try
            {
                using (CultureHelper.Use(Culture, Culture))
                {
                    Items = Map(await PublicMenus.GetTreeAsync(CMSConsts.MenuContextType, null, name));
                }
            }
            catch (Exception exception)
            {
                Logger.LogWarning(exception, "SufiCMS menu block could not load menu {MenuName}", name);
                Items = Array.Empty<MenuLink>();
            }

            UseStarterLinksWhenNeeded();
            return;
        }

        // Headless delivery (PublicHost) passes the published menu on the render context.
        if (Context.Menu.Count > 0)
        {
            Items = MapDelivery(Context.Menu);
            UseStarterLinksWhenNeeded();
            return;
        }

        if (await TryLoadSiteMenuAsync())
        {
            UseStarterLinksWhenNeeded();
            return;
        }

        Items = (await PublicCms.GetNavigationAsync(Culture))
            .OrderBy(i => i.Order)
            .Select(i => new MenuLink(i.Title, MenuItemUrlRules.ToPublicHref(i.Url, CurrentPath, EnabledCultures), false, Array.Empty<MenuLink>()))
            .Where(item => !CmsPublicMenuLinks.IsInPageAnchor(item.Url))
            .ToList();
        UseStarterLinksWhenNeeded();
    }

    private void UseStarterLinksWhenNeeded()
    {
        if (CmsPublicMenuLinks.NeedsStarterLinks(CollectUrls(Items)))
        {
            Items = Array.Empty<MenuLink>();
        }
        else
        {
            Items = WithoutAnchors(Items);
        }

        EnsureVisibleMenu();
        Items = WithoutUnpublishedOptionalPages(Items);
    }

    private async Task<HashSet<string>> LoadPublishedOptionalPagesAsync()
    {
        var published = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var slug in CmsPublicMenuLinks.OptionalPageSlugs)
        {
            try
            {
                var page = await PublicCms.GetPageAsync(new GetPublishedPageInput
                {
                    Slug = slug,
                    Kind = PageKind.Page,
                    Culture = Culture
                });
                if (page != null)
                {
                    published.Add(slug);
                }
            }
            catch (Exception exception)
            {
                Logger.LogDebug(exception, "SufiCMS menu could not check published page {Slug}", slug);
            }
        }

        return published;
    }

    private IReadOnlyList<MenuLink> WithoutUnpublishedOptionalPages(IEnumerable<MenuLink> items) =>
        items.Where(item =>
            {
                var slug = CmsPublicMenuLinks.OptionalPageSlug(item.Url);
                return slug == null || _publishedOptionalPages.Contains(slug);
            })
            .Select(item => item with { Children = WithoutUnpublishedOptionalPages(item.Children) })
            .ToList();

    private static IReadOnlyList<MenuLink> WithoutAnchors(IEnumerable<MenuLink> items) =>
        items.Where(item => !CmsPublicMenuLinks.IsInPageAnchor(item.Url))
            .Select(item => item with { Children = WithoutAnchors(item.Children) })
            .ToList();

    private static IEnumerable<string?> CollectUrls(IEnumerable<MenuLink> items)
    {
        foreach (var item in items)
        {
            yield return item.Url;
            foreach (var child in CollectUrls(item.Children))
            {
                yield return child;
            }
        }
    }

    /// <summary>
    /// A published menu wins. When that menu is missing, the header still shows Home, About, Contact, and Blog.
    /// </summary>
    private void EnsureVisibleMenu()
    {
        if (Items.Count > 0)
        {
            return;
        }

        var items = new List<MenuLink>
        {
            new(Text("Public:Home", "Home"), LocalUrl("/"), false, Array.Empty<MenuLink>())
        };
        if (_publishedOptionalPages.Contains("about"))
        {
            items.Add(new MenuLink(Text("Public:About", "About"), LocalUrl("/p/about"), false, Array.Empty<MenuLink>()));
        }

        if (_publishedOptionalPages.Contains("contact"))
        {
            items.Add(new MenuLink(Text("Public:Contact", "Contact"), LocalUrl("/p/contact"), false, Array.Empty<MenuLink>()));
        }

        items.Add(new MenuLink(Text("Public:Blog:Title", "Blog"), LocalUrl("/blog"), false, Array.Empty<MenuLink>()));
        Items = items;
    }

    private string Text(string key, string fallback)
    {
        var localized = L[key];
        return localized.ResourceNotFound || string.IsNullOrWhiteSpace(localized.Value) ? fallback : localized.Value;
    }

    /// <summary>
    /// Header and footer menu blocks have no menu name. They follow the site's selected menu,
    /// or the seeded public Default menu when the site has not saved one yet.
    /// </summary>
    private async Task<bool> TryLoadSiteMenuAsync()
    {
        if (Context.Site.NavigationMenuId is Guid menuId)
        {
            try
            {
                List<PublicMenuItemTreeDto>? selected;
                using (CultureHelper.Use(Culture, Culture))
                {
                    selected = await PublicMenus.GetTreeByIdAsync(menuId);
                }
                if (selected != null)
                {
                    Items = Map(selected);
                    return true;
                }
            }
            catch (Exception exception)
            {
                Logger.LogWarning(exception, "SufiCMS menu block could not load menu {MenuId}", menuId);
            }
        }

        try
        {
            List<PublicMenuItemTreeDto> fallback;
            using (CultureHelper.Use(Culture, Culture))
            {
                fallback = await PublicMenus.GetTreeAsync(
                    CMSConsts.DefaultNavigationMenuContextType,
                    null,
                    CMSConsts.DefaultNavigationMenuName);
            }
            if (fallback.Count > 0)
            {
                Items = Map(fallback);
                return true;
            }
        }
        catch (Exception exception)
        {
            Logger.LogWarning(exception, "SufiCMS menu block could not load the default public menu");
        }

        return false;
    }

    protected RenderFragment RenderItems(IReadOnlyList<MenuLink> items) => builder => BuildList(builder, items);

    private void BuildList(RenderTreeBuilder builder, IReadOnlyList<MenuLink> items)
    {
        builder.OpenElement(0, "ul");
        foreach (var item in items)
        {
            builder.OpenElement(1, "li");
            if (string.IsNullOrWhiteSpace(item.Url))
            {
                builder.OpenElement(2, "span");
                builder.AddContent(3, item.Title);
                builder.CloseElement();
            }
            else
            {
                builder.OpenElement(4, "a");
                builder.AddAttribute(5, "href", item.Url);
                if (IsCurrent(item.Url))
                {
                    builder.AddAttribute(6, "aria-current", "page");
                }

                if (item.NewTab)
                {
                    builder.AddAttribute(7, "target", "_blank");
                }

                if (item.NewTab || MenuItemUrlRules.IsExternal(item.Url))
                {
                    builder.AddAttribute(8, "rel", "noopener");
                }

                builder.AddContent(9, item.Title);
                builder.CloseElement();
            }

            if (item.Children.Count > 0)
            {
                builder.OpenRegion(10);
                BuildList(builder, item.Children);
                builder.CloseRegion();
            }

            builder.CloseElement();
        }

        builder.CloseElement();
    }

    protected bool IsCurrent(string url) =>
        MenuItemUrlRules.IsPageCurrent(url, CurrentPath, CurrentFragment);

    private IReadOnlyCollection<string> EnabledCultures =>
        Context.Site.Cultures
            .Select(culture => culture.Name)
            .Where(name => !string.IsNullOrWhiteSpace(name))
            .ToList();

    private string CurrentFragment
    {
        get
        {
            string uri;
            try
            {
                uri = NavigationManager.Uri;
            }
            catch (InvalidOperationException)
            {
                // Static HTML rendering has no circuit, so the navigation manager is not ready.
                // The request path still marks the current page; the fragment is only a hash.
                return string.Empty;
            }

            var hash = uri.IndexOf('#');
            if (hash < 0 || hash >= uri.Length - 1)
            {
                return string.Empty;
            }

            var fragment = uri.Substring(hash + 1);
            var query = fragment.IndexOf('?');
            return query >= 0 ? fragment.Substring(0, query) : fragment;
        }
    }

    private IReadOnlyList<MenuLink> Map(IEnumerable<PublicMenuItemTreeDto> items) =>
        items
            .Where(i => i.IsActive && i.IsVisible && i.Kind != MenuItemKind.Separator)
            .OrderBy(i => i.DisplayOrder)
            .Select(i => new MenuLink(
                string.IsNullOrWhiteSpace(i.DisplayName) ? i.Name : i.DisplayName,
                i.Kind is MenuItemKind.Container or MenuItemKind.Heading
                    ? null
                    : MenuItemUrlRules.ToPublicHref(MenuItemUrlRules.Resolve(i.Url, i.CultureUrls, Culture), CurrentPath, EnabledCultures),
                i.LinkTarget == MenuLinkTarget.NewTab,
                Map(i.Children)))
            .ToList();

    private IReadOnlyList<MenuLink> MapDelivery(IEnumerable<CmsDeliveryMenuNodeDto> nodes) =>
        nodes
            .OrderBy(node => node.Order)
            .Select(node => new MenuLink(
                node.Title,
                string.IsNullOrWhiteSpace(node.Url)
                    ? null
                    : MenuItemUrlRules.ToPublicHref(node.Url, CurrentPath, EnabledCultures),
                node.OpenInNewTab,
                MapDelivery(node.Children)))
            .ToList();

    protected sealed record MenuLink(string Title, string? Url, bool NewTab, IReadOnlyList<MenuLink> Children);
}
