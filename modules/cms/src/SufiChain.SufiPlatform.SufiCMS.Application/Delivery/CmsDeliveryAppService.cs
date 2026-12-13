using System.Net;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Logging;
using SufiChain.SufiPlatform.Application.Dtos;
using SufiChain.SufiPlatform.Application.Services;
using SufiChain.SufiPlatform.Menus.Menus;
using SufiChain.SufiPlatform.SufiCMS.Localization;
using SufiChain.SufiPlatform.SufiCMS.Pages;
using SufiChain.SufiPlatform.SufiCMS.Seo;
using SufiChain.SufiPlatform.SufiCMS.Site;
using Volo.Abp.Domain.Entities;
using Volo.Abp.Localization;

namespace SufiChain.SufiPlatform.SufiCMS.Delivery;

[AllowAnonymous]
public class CmsDeliveryAppService : SufiApplicationService, ICmsDeliveryAppService
{
    protected IPublicCmsAppService PublicCms { get; }
    protected IPublicSeoAppService PublicSeo { get; }
    protected CmsSiteSettingsProvider SiteSettingsProvider { get; }
    protected CmsSiteIdentityProvider IdentityProvider { get; }
    protected IPageRepository PageRepository { get; }
    protected IPublicMenuAppService Menus { get; }
    protected ICmsPublicHostGate Hosts { get; }

    public CmsDeliveryAppService(
        IPublicCmsAppService publicCms,
        IPublicSeoAppService publicSeo,
        CmsSiteSettingsProvider siteSettingsProvider,
        CmsSiteIdentityProvider identityProvider,
        IPageRepository pageRepository,
        IPublicMenuAppService menus,
        ICmsPublicHostGate hosts)
    {
        PublicCms = publicCms;
        PublicSeo = publicSeo;
        SiteSettingsProvider = siteSettingsProvider;
        IdentityProvider = identityProvider;
        PageRepository = pageRepository;
        Menus = menus;
        Hosts = hosts;
        LocalizationResource = typeof(SufiCMSResource);
    }

    public virtual async Task<CmsDeliveryResolutionDto> ResolveAsync(CmsDeliveryResolveInput input)
    {
        using var hold = await Hosts.OpenAsync(input.Host);
        using var tenant = hold.Activate(CurrentTenant);
        if (hold.Reject)
        {
            return UnknownHost(input.Path, hold.Decision.RequestedHost);
        }

        var settings = await SiteSettingsProvider.GetOrCreateAsync();
        var enabled = settings.GetEnabledCultures();
        var plan = CmsDeliveryResolver.Plan(input.Path, input.Culture, settings.DefaultCulture, enabled);
        if (enabled.Count == 0)
        {
            Logger.LogWarning(
                "CMS site EnabledCultures is empty while resolving {Path}. Built-in cultures fa, en, ar, and es are still accepted.",
                plan.Path);
        }
        else if (plan.CultureMissingFromSite)
        {
            Logger.LogWarning(
                "CMS site EnabledCultures ({EnabledCultures}) does not include {Culture} for {Path}. The built-in culture is still resolved.",
                string.Join(",", enabled),
                plan.Culture,
                plan.Path);
        }
        PublicRedirectRuleDto? redirect = null;
        if (CmsDeliveryResolver.AllowsRedirect(plan.Path))
        {
            redirect = await FindRedirectAsync(plan.Path);
        }

        redirect ??= HostRedirect(hold.Decision, plan.Path);
        CmsPublishedPageDto? content = null;
        CmsDeliveryListingDto? listing = null;
        if (plan.IsSharePreview)
        {
            content = string.IsNullOrWhiteSpace(plan.Slug)
                ? null
                : await PublicCms.GetSharedPreviewAsync(plan.Slug);
        }
        else if (redirect == null && !plan.IsTerminal)
        {
            content = await LoadContentAsync(plan, settings);
            listing = await LoadListingAsync(plan, input);
            if (content == null && plan.Kind is CmsDeliveryResolutionKind.Page or CmsDeliveryResolutionKind.Post)
            {
                Logger.LogWarning(
                    "CMS public route {Path} has no live published variant for slug {Slug} in culture {Culture}. The page row or its published HTML is missing.",
                    plan.Path,
                    plan.Slug,
                    plan.Culture);
            }

            redirect ??= await HostSiteOnlyRedirectAsync(hold.Decision, plan, content);
        }

        var resolution = CmsDeliveryResolver.Complete(plan, new CmsDeliveryResolveFacts
        {
            Host = input.Host,
            TenantId = CurrentTenant.Id,
            PublicHosts = settings.GetPublicHosts(),
            Redirect = redirect,
            Content = content,
            Listing = listing
        });
        RewriteResolution(resolution, hold.Decision);
        return resolution;
    }

    public virtual async Task<CmsDeliveryBundleDto> GetBundleAsync(string? culture, string? host = null)
    {
        using var hold = await Hosts.OpenAsync(host);
        using var tenant = hold.Activate(CurrentTenant);
        RejectIfUnknown(hold, host);
        var site = await PublicCms.GetSiteAsync();
        var selected = MatchCulture(site, culture) ?? site.DefaultCulture;
        site.Identity = await IdentityProvider.GetAsync(selected, site.DefaultCulture);
        var identities = new Dictionary<string, CmsSiteIdentityDto>(StringComparer.OrdinalIgnoreCase);
        foreach (var item in site.Cultures)
        {
            identities[item.Name] = await IdentityProvider.GetAsync(item.Name, site.DefaultCulture);
        }

        var bundle = new CmsDeliveryBundleDto
        {
            Stamp = await PublicCms.GetContentVersionAsync(),
            Culture = selected,
            IsRightToLeft = SiteSettings.IsRightToLeft(selected),
            Site = site,
            Theme = new CmsDeliveryThemeDto
            {
                DesignTokens = site.DesignTokens,
                CssUrl = site.CssUrl,
                JsUrl = site.JsUrl,
                ExternalStylesheets = site.ExternalStylesheets,
                ExternalScripts = site.ExternalScripts,
                PublishedHash = site.PublishedHash
            },
            Header = await FindPartAsync(site.HeaderPartialId, selected),
            Footer = await FindPartAsync(site.FooterPartialId, selected),
            NotFoundPage = await FindPartAsync(site.NotFoundPageId, selected),
            ErrorPage = await FindPartAsync(site.ErrorPageId, selected),
            Layouts = await LoadLayoutsAsync(selected),
            Menu = await LoadMenuAsync(site, selected),
            Navigation = await PublicCms.GetNavigationAsync(selected),
            PublicHosts = site.PublicHosts,
            Identities = identities
        };
        RewriteBundle(bundle, hold.Decision);
        return bundle;
    }

    public virtual async Task<CmsDeliveryStampDto> GetStampAsync(string? host = null)
    {
        using var hold = await Hosts.OpenAsync(host);
        using var tenant = hold.Activate(CurrentTenant);
        RejectIfUnknown(hold, host);
        var now = Clock.Now;
        var boundaries = await PageRepository.GetScheduleBoundariesAsync();
        return new CmsDeliveryStampDto
        {
            Stamp = await PublicCms.GetContentVersionAsync(),
            NextScheduleBoundary = CmsScheduleFreshness.Next(now, boundaries),
            PurgeWebhookEvents = SufiChain.SufiPlatform.SufiCMS.CmsWebhookEvents.All.ToList()
        };
    }

    public virtual async Task<CmsDeliveryRobotsDto> GetRobotsAsync(string? host, string? environmentName)
    {
        using var hold = await Hosts.OpenAsync(host);
        using var tenant = hold.Activate(CurrentTenant);
        RejectIfUnknown(hold, host);
        var robots = await PublicSeo.GetRobotsAsync();
        return CmsDeliveryRobots.Build(robots.Body, environmentName, host);
    }

    public virtual async Task<CmsDeliverySitemapDto> GetSitemapAsync(string? host)
    {
        using var hold = await Hosts.OpenAsync(host);
        using var tenant = hold.Activate(CurrentTenant);
        RejectIfUnknown(hold, host);
        var sitemap = new CmsDeliverySitemapDto
        {
            Host = CmsPublicHosts.Normalize(host),
            Urls = await PublicSeo.GetDeliverySitemapAsync()
        };
        RewriteSitemap(sitemap, hold.Decision);
        return sitemap;
    }

    protected virtual async Task<PublicRedirectRuleDto?> FindRedirectAsync(string path)
    {
        var candidates = new List<string> { path };
        if (path.Length > 1)
        {
            candidates.Add(path + "/");
        }

        foreach (var candidate in candidates.Distinct(StringComparer.OrdinalIgnoreCase))
        {
            var rule = await PublicSeo.FindRedirectAsync(candidate);
            if (rule != null)
            {
                return rule;
            }
        }

        return null;
    }

    protected virtual async Task<CmsPublishedPageDto?> LoadContentAsync(CmsDeliveryRoutePlan plan, SiteSettings settings)
    {
        return plan.Kind switch
        {
            CmsDeliveryResolutionKind.Page => await PublicCms.GetPageAsync(new GetPublishedPageInput
            {
                Slug = string.IsNullOrWhiteSpace(plan.Slug) ? CMSConsts.HomeSlug : plan.Slug,
                Kind = PageKind.Page,
                Culture = plan.Culture
            }),
            CmsDeliveryResolutionKind.Post => await PublicCms.GetPageAsync(new GetPublishedPageInput
            {
                Slug = plan.Slug ?? string.Empty,
                Kind = PageKind.Post,
                Culture = plan.Culture
            }),
            CmsDeliveryResolutionKind.BlogArchive => await PublicCms.GetPageAsync(new GetPublishedPageInput
            {
                Slug = CMSConsts.BlogSlug,
                Kind = PageKind.Page,
                Culture = plan.Culture
            }) ?? SyntheticBlogIndex(settings, plan.Culture),
            CmsDeliveryResolutionKind.Search => await PublicCms.GetPageAsync(new GetPublishedPageInput
            {
                Slug = CMSConsts.SearchSlug,
                Kind = PageKind.Page,
                Culture = plan.Culture
            }),
            _ => null
        };
    }

    /// <summary>
    /// The blog index is a public route even before a blog page is published. The head still needs a title,
    /// description, canonical, and hreflang for the site default culture.
    /// </summary>
    protected virtual CmsPublishedPageDto SyntheticBlogIndex(SiteSettings settings, string? culture)
    {
        var selected = string.IsNullOrWhiteSpace(culture)
            ? (string.IsNullOrWhiteSpace(settings.DefaultCulture) ? "en" : settings.DefaultCulture)
            : culture;
        string title;
        string? description;
        using (CultureHelper.Use(selected, selected))
        {
            var localizedTitle = L["Public:Blog:MetaTitle"];
            var localizedDescription = L["Public:Blog:MetaDescription"];
            title = localizedTitle.ResourceNotFound ? "Blog" : localizedTitle.Value;
            description = localizedDescription.ResourceNotFound ? null : localizedDescription.Value;
        }

        var cultures = settings.GetEnabledCultures();
        if (cultures.Count == 0)
        {
            cultures = new[] { selected };
        }

        return new CmsPublishedPageDto
        {
            Kind = PageKind.Page,
            Slug = CMSConsts.BlogSlug,
            Culture = selected,
            IsRightToLeft = SiteSettings.IsRightToLeft(selected),
            Url = CmsUrls.Localize(CmsUrls.BlogPath, selected, settings.DefaultCulture),
            Title = title,
            MetaTitle = title,
            MetaDescription = description,
            Html = "<main><h1>" + WebUtility.HtmlEncode(title) + "</h1><cms-block name=\"blog.list\"></cms-block></main>",
            Alternates = cultures.Select(item => new CmsAlternateDto
            {
                Culture = item,
                Url = CmsUrls.Localize(CmsUrls.BlogPath, item, settings.DefaultCulture)
            }).ToList()
        };
    }

    protected virtual async Task<CmsDeliveryListingDto?> LoadListingAsync(CmsDeliveryRoutePlan plan, CmsDeliveryResolveInput input)
    {
        var skip = Math.Max(0, input.SkipCount);
        var take = Math.Clamp(input.MaxResultCount <= 0 ? 10 : input.MaxResultCount, 1, 50);
        if (plan.Kind == CmsDeliveryResolutionKind.BlogArchive)
        {
            var posts = await PublicCms.GetPostsAsync(new GetPublishedPostsInput
            {
                Kind = PageKind.Post,
                Culture = plan.Culture,
                SkipCount = skip,
                MaxResultCount = take
            });
            return ToListing(posts, skip, take, category: null, query: null);
        }

        if (plan.Kind == CmsDeliveryResolutionKind.Category)
        {
            var posts = await PublicCms.GetPostsAsync(new GetPublishedPostsInput
            {
                Kind = PageKind.Post,
                Culture = plan.Culture,
                Category = plan.Slug,
                SkipCount = skip,
                MaxResultCount = take
            });
            return ToListing(posts, skip, take, plan.Slug, query: null);
        }

        if (plan.Kind == CmsDeliveryResolutionKind.Search)
        {
            var results = await PublicCms.SearchAsync(new CmsSearchInput
            {
                Query = input.Query ?? string.Empty,
                Culture = plan.Culture,
                SkipCount = skip,
                MaxResultCount = take
            });
            return new CmsDeliveryListingDto
            {
                Query = input.Query,
                SkipCount = skip,
                MaxResultCount = take,
                TotalCount = results.TotalCount,
                Items = results.Items.Select(item => new CmsPostSummaryDto
                {
                    Id = item.PageId,
                    Title = item.Title,
                    Url = item.Url,
                    Excerpt = item.Snippet,
                    PublishedAt = item.PublishedAt
                }).ToList()
            };
        }

        return null;
    }

    protected virtual async Task<CmsPublishedPageDto?> FindPartAsync(Guid? id, string culture)
    {
        return id.HasValue ? await PublicCms.GetPageByIdAsync(id.Value, culture) : null;
    }

    protected virtual async Task<List<CmsDeliveryLayoutDto>> LoadLayoutsAsync(string culture)
    {
        var templates = await PageRepository.GetFilteredListAsync(new PageListFilter
        {
            Kind = PageKind.Template,
            Status = PageStatus.Published,
            IsSectionTemplate = false
        });
        var layouts = new List<CmsDeliveryLayoutDto>();
        foreach (var template in templates.Where(page => page.IsLive(Clock.Now)))
        {
            var published = await PublicCms.GetPageByIdAsync(template.Id, culture);
            if (published == null)
            {
                continue;
            }

            layouts.Add(new CmsDeliveryLayoutDto
            {
                Id = published.Id,
                Slug = published.Slug,
                Title = published.Title,
                Culture = published.Culture,
                Html = published.Html,
                Css = published.Css
            });
        }

        return layouts;
    }

    protected virtual async Task<List<CmsDeliveryMenuNodeDto>> LoadMenuAsync(CmsSiteDto site, string culture)
    {
        var selected = string.IsNullOrWhiteSpace(culture) ? site.DefaultCulture : culture;
        using (CultureHelper.Use(selected, selected))
        {
            try
            {
                List<PublicMenuItemTreeDto>? tree = null;
                if (site.NavigationMenuId is Guid menuId)
                {
                    tree = await Menus.GetTreeByIdAsync(menuId);
                }

                if (tree == null || tree.Count == 0)
                {
                    tree = await Menus.GetTreeAsync(
                        CMSConsts.DefaultNavigationMenuContextType,
                        null,
                        CMSConsts.DefaultNavigationMenuName);
                }

                if (tree.Count > 0)
                {
                    return MapMenu(tree, selected, site);
                }
            }
            catch (Exception exception)
            {
                Logger.LogWarning(exception, "SufiCMS delivery bundle could not load the public menu");
            }
        }

        var navigation = await PublicCms.GetNavigationAsync(culture);
        return navigation
            .OrderBy(item => item.Order)
            .Select(item => new CmsDeliveryMenuNodeDto
            {
                Id = item.PageId,
                Title = item.Title,
                Url = item.Url,
                Order = item.Order
            })
            .Where(item => !CmsPublicMenuLinks.IsInPageAnchor(item.Url))
            .ToList();
    }

    protected virtual List<CmsDeliveryMenuNodeDto> MapMenu(IEnumerable<PublicMenuItemTreeDto> items, string culture, CmsSiteDto site)
    {
        var enabled = site.Cultures.Select(item => item.Name).ToList();
        var current = CmsUrls.Localize("/", culture, site.DefaultCulture);
        return items
            .Where(item => item.IsActive && item.IsVisible && item.Kind != MenuItemKind.Separator)
            .OrderBy(item => item.DisplayOrder)
            .Select(item => new CmsDeliveryMenuNodeDto
            {
                Id = item.Id,
                Title = string.IsNullOrWhiteSpace(item.DisplayName) ? item.Name : item.DisplayName,
                Url = item.Kind is MenuItemKind.Container or MenuItemKind.Heading
                    ? null
                    : MenuItemUrlRules.ToPublicHref(MenuItemUrlRules.Resolve(item.Url, item.CultureUrls, culture), current, enabled),
                Order = item.DisplayOrder,
                OpenInNewTab = item.LinkTarget == MenuLinkTarget.NewTab,
                Children = MapMenu(item.Children, culture, site)
            })
            .Where(item => !CmsPublicMenuLinks.IsInPageAnchor(item.Url))
            .ToList();
    }

    protected static CmsDeliveryListingDto ToListing(
        PagedResultDto<CmsPostSummaryDto> posts,
        int skip,
        int take,
        string? category,
        string? query) =>
        new()
        {
            Category = category,
            Query = query,
            SkipCount = skip,
            MaxResultCount = take,
            TotalCount = posts.TotalCount,
            Items = posts.Items.ToList()
        };

    protected static string? MatchCulture(CmsSiteDto site, string? culture)
    {
        if (string.IsNullOrWhiteSpace(culture))
        {
            return null;
        }

        return site.Cultures.FirstOrDefault(item => string.Equals(item.Name, culture.Trim(), StringComparison.OrdinalIgnoreCase))?.Name;
    }

    protected virtual void RejectIfUnknown(CmsPublicHostHold hold, string? host)
    {
        if (hold.Reject)
        {
            throw new EntityNotFoundException(typeof(CmsCustomDomain), host ?? string.Empty);
        }
    }

    protected virtual CmsDeliveryResolutionDto UnknownHost(string? path, string? host) =>
        new()
        {
            Kind = CmsDeliveryResolutionKind.NotFound,
            StatusCode = 404,
            Path = CmsDeliveryResolver.NormalizePath(path),
            RequestedHost = host,
            UsesHostTenant = false,
            PublicHostMatched = false
        };

    protected virtual PublicRedirectRuleDto? HostRedirect(CmsPublicHostDecision decision, string path)
    {
        var redirect = CmsPublicHostDirectory.SubdomainToCustom(decision, path);
        if (redirect == null || !CmsDeliveryResolver.AllowsRedirect(path))
        {
            return null;
        }

        return new PublicRedirectRuleDto
        {
            FromPath = path,
            ToPath = redirect.ToPath,
            Type = RedirectType.Permanent
        };
    }

    protected virtual async Task<PublicRedirectRuleDto?> HostSiteOnlyRedirectAsync(
        CmsPublicHostDecision decision,
        CmsDeliveryRoutePlan plan,
        CmsPublishedPageDto? content)
    {
        if (content != null || plan.Kind is not (CmsDeliveryResolutionKind.Page or CmsDeliveryResolutionKind.Post))
        {
            return null;
        }

        bool hostHasContent;
        using (CurrentTenant.Change(null))
        {
            var hostSettings = await SiteSettingsProvider.GetOrCreateAsync();
            hostHasContent = await LoadContentAsync(plan, hostSettings) != null;
        }

        var redirect = CmsPublicHostDirectory.HostSitePath(decision, plan.Path, hostHasContent);
        if (redirect == null)
        {
            return null;
        }

        return new PublicRedirectRuleDto
        {
            FromPath = plan.Path,
            ToPath = redirect.ToPath,
            Type = RedirectType.Permanent
        };
    }

    protected virtual void RewriteResolution(CmsDeliveryResolutionDto resolution, CmsPublicHostDecision decision)
    {
        if (!CanRewrite(decision))
        {
            return;
        }

        if (resolution.Page != null)
        {
            resolution.Page = CopyPage(resolution.Page);
            RewritePage(resolution.Page, decision);
        }

        if (resolution.Listing == null)
        {
            return;
        }

        resolution.Listing.Items = resolution.Listing.Items.Select(item => new CmsPostSummaryDto
        {
            Id = item.Id,
            Slug = item.Slug,
            Culture = item.Culture,
            Url = CmsPublicOrigin.Rewrite(item.Url, decision.PublicOrigin!, decision.AllowedHosts),
            Title = item.Title,
            Excerpt = item.Excerpt,
            CoverImageUrl = item.CoverImageUrl,
            PublishedAt = item.PublishedAt,
            AuthorUserId = item.AuthorUserId,
            Tags = item.Tags.ToList()
        }).ToList();
    }

    protected virtual void RewriteBundle(CmsDeliveryBundleDto bundle, CmsPublicHostDecision decision)
    {
        if (!CanRewrite(decision))
        {
            return;
        }

        bundle.Header = CopyAndRewrite(bundle.Header, decision);
        bundle.Footer = CopyAndRewrite(bundle.Footer, decision);
        bundle.NotFoundPage = CopyAndRewrite(bundle.NotFoundPage, decision);
        bundle.ErrorPage = CopyAndRewrite(bundle.ErrorPage, decision);
        bundle.Navigation = bundle.Navigation.Select(item => new CmsNavigationItemDto
        {
            PageId = item.PageId,
            Title = item.Title,
            Url = CmsPublicOrigin.Rewrite(item.Url, decision.PublicOrigin!, decision.AllowedHosts),
            Order = item.Order
        }).ToList();

        RewriteMenu(bundle.Menu, decision);
    }

    protected virtual void RewriteSitemap(CmsDeliverySitemapDto sitemap, CmsPublicHostDecision decision)
    {
        if (!CanRewrite(decision))
        {
            return;
        }

        sitemap.Urls = sitemap.Urls.Select(url => new SitemapUrlDto
        {
            Location = CmsPublicOrigin.Rewrite(url.Location, decision.PublicOrigin!, decision.AllowedHosts),
            LastModified = url.LastModified,
            Priority = url.Priority,
            ChangeFrequency = url.ChangeFrequency,
            Culture = url.Culture,
            NoIndex = url.NoIndex,
            ExpiresAt = url.ExpiresAt,
            Alternates = url.Alternates.Select(alternate => new SitemapAlternateDto
            {
                Culture = alternate.Culture,
                Location = CmsPublicOrigin.Rewrite(alternate.Location, decision.PublicOrigin!, decision.AllowedHosts)
            }).ToList()
        }).ToList();
    }

    protected static bool CanRewrite(CmsPublicHostDecision decision) =>
        decision.Enabled
        && decision.Kind == CmsPublicHostDecisionKind.Tenant
        && !string.IsNullOrEmpty(decision.PublicOrigin);

    protected static CmsPublishedPageDto? CopyAndRewrite(CmsPublishedPageDto? page, CmsPublicHostDecision decision)
    {
        if (page == null)
        {
            return null;
        }

        var copy = CopyPage(page);
        RewritePage(copy, decision);
        return copy;
    }

    protected static void RewritePage(CmsPublishedPageDto page, CmsPublicHostDecision decision)
    {
        var origin = decision.PublicOrigin!;
        page.Url = CmsPublicOrigin.Rewrite(page.Url, origin, decision.AllowedHosts);
        if (!string.IsNullOrWhiteSpace(page.CanonicalUrl))
        {
            page.CanonicalUrl = CmsPublicOrigin.Rewrite(page.CanonicalUrl, origin, decision.AllowedHosts);
        }

        page.Alternates = page.Alternates.Select(alternate => new CmsAlternateDto
        {
            Culture = alternate.Culture,
            Url = CmsPublicOrigin.Rewrite(alternate.Url, origin, decision.AllowedHosts)
        }).ToList();
    }

    protected static void RewriteMenu(List<CmsDeliveryMenuNodeDto> nodes, CmsPublicHostDecision decision)
    {
        foreach (var node in nodes)
        {
            if (!string.IsNullOrWhiteSpace(node.Url))
            {
                node.Url = CmsPublicOrigin.Rewrite(node.Url, decision.PublicOrigin!, decision.AllowedHosts);
            }

            RewriteMenu(node.Children, decision);
        }
    }

    protected static CmsPublishedPageDto CopyPage(CmsPublishedPageDto page) =>
        new()
        {
            Id = page.Id,
            VariantId = page.VariantId,
            Kind = page.Kind,
            Slug = page.Slug,
            Culture = page.Culture,
            IsRightToLeft = page.IsRightToLeft,
            Url = page.Url,
            Title = page.Title,
            Excerpt = page.Excerpt,
            Html = page.Html,
            Css = page.Css,
            Js = page.Js,
            CssUrl = page.CssUrl,
            JsUrl = page.JsUrl,
            Hash = page.Hash,
            PublishedAt = page.PublishedAt,
            LastModifiedAt = page.LastModifiedAt,
            AuthorUserId = page.AuthorUserId,
            TemplateId = page.TemplateId,
            CoverImageFileId = page.CoverImageFileId,
            CoverImageUrl = page.CoverImageUrl,
            MetaTitle = page.MetaTitle,
            MetaDescription = page.MetaDescription,
            OgImageUrl = page.OgImageUrl,
            CanonicalUrl = page.CanonicalUrl,
            NoIndex = page.NoIndex,
            ShowBreadcrumb = page.ShowBreadcrumb,
            ExpiresAt = page.ExpiresAt,
            Alternates = page.Alternates.Select(alternate => new CmsAlternateDto { Culture = alternate.Culture, Url = alternate.Url }).ToList(),
            Tags = page.Tags.ToList(),
            IsPreview = page.IsPreview,
            Blocks = page.Blocks.ToList()
        };
}
