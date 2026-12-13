using System.Globalization;
using Microsoft.AspNetCore.Authorization;
using SufiChain.SufiPlatform.Application.Dtos;
using SufiChain.SufiPlatform.Application.Services;
using SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare.Knowledge;
using SufiChain.SufiPlatform.SufiCMS.Caching;
using SufiChain.SufiPlatform.SufiCMS.Features;
using SufiChain.SufiPlatform.SufiCMS.Html;
using SufiChain.SufiPlatform.SufiCMS.Localization;
using SufiChain.SufiPlatform.SufiCMS.Pages;
using SufiChain.SufiPlatform.SufiCMS.Site;
using SufiChain.SufiPlatform.Tags.Tags;
using SufiChain.SufiPlatform.Users;
using Volo.Abp.Caching;

namespace SufiChain.SufiPlatform.SufiCMS.Delivery;

[AllowAnonymous]
public class PublicCmsAppService : SufiApplicationService, IPublicCmsAppService
{
    protected IPageRepository PageRepository { get; }
    protected ICmsPreviewShareTokenRepository ShareTokenRepository { get; }
    protected CmsSiteSettingsProvider SiteSettingsProvider { get; }
    protected CmsDeliveryBuilder Builder { get; }
    protected ICMSCacheStampService StampService { get; }
    protected IDistributedCache<CMSSiteCacheItem> SiteCache { get; }
    protected IDistributedCache<CMSPageCacheItem> PageCache { get; }
    protected IDistributedCache<CMSPostListCacheItem> PostCache { get; }
    protected IDistributedCache<CMSNavigationCacheItem> NavigationCache { get; }
    protected ITagRepository TagRepository { get; }
    protected ITagLinkRepository TagLinkRepository { get; }
    protected CmsSiteIdentityProvider IdentityProvider { get; }

    public PublicCmsAppService(
        IPageRepository pageRepository,
        ICmsPreviewShareTokenRepository shareTokenRepository,
        CmsSiteSettingsProvider siteSettingsProvider,
        CmsDeliveryBuilder builder,
        ICMSCacheStampService stampService,
        IDistributedCache<CMSSiteCacheItem> siteCache,
        IDistributedCache<CMSPageCacheItem> pageCache,
        IDistributedCache<CMSPostListCacheItem> postCache,
        IDistributedCache<CMSNavigationCacheItem> navigationCache,
        ITagRepository tagRepository,
        ITagLinkRepository tagLinkRepository,
        CmsSiteIdentityProvider identityProvider)
    {
        IdentityProvider = identityProvider;
        PageRepository = pageRepository;
        ShareTokenRepository = shareTokenRepository;
        SiteSettingsProvider = siteSettingsProvider;
        Builder = builder;
        StampService = stampService;
        SiteCache = siteCache;
        PageCache = pageCache;
        PostCache = postCache;
        NavigationCache = navigationCache;
        TagRepository = tagRepository;
        TagLinkRepository = tagLinkRepository;
        LocalizationResource = typeof(SufiCMSResource);
        ObjectMapperContext = typeof(SufiCMSApplicationModule);
    }

    public virtual async Task<CmsSiteDto> GetSiteAsync()
    {
        var stamp = await StampService.GetStampAsync(CurrentTenant.Id, CMSCacheBuckets.Site);
        var key = Key(CMSCacheBuckets.Site);
        var cached = await SiteCache.GetAsync(key);
        var site = cached?.Stamp == stamp ? cached.Site : null;
        if (site == null)
        {
            var settings = await SiteSettingsProvider.GetOrCreateAsync();
            site = Builder.BuildSite(settings, null, draft: false);
            await SiteCache.SetAsync(key, new CMSSiteCacheItem { Stamp = stamp, Site = site });
        }

        site = CmsDeliveryBuilder.Detach(site);
        var culture = SelectIdentityCulture(site);
        site.Identity = await IdentityProvider.GetAsync(culture, site.DefaultCulture);
        var launcher = LazyServiceProvider.LazyGetService<IVisitorChatLauncherSource>();
        site.VisitorChatLauncher = launcher != null
            && await launcher.IsEnabledAsync()
            && !site.EmbedsLiveChatWidget;
        site.EngagementEnabled = await FeatureChecker.IsEnabledAsync(CMSFeatures.EnableEngagement);
        return site;
    }

    public virtual async Task<CmsPublishedPageDto?> GetPageAsync(GetPublishedPageInput input)
    {
        var kind = input.Kind ?? PageKind.Page;
        var slug = string.IsNullOrWhiteSpace(input.Slug) ? CMSConsts.HomeSlug : Page.NormalizeSlug(input.Slug);
        var stamp = await StampService.GetStampAsync(CurrentTenant.Id, CMSCacheBuckets.Pages);
        var key = Key($"slug:{kind}:{slug}:{input.Culture}");
        var cached = await PageCache.GetAsync(key);
        if (cached?.Stamp == stamp)
        {
            return cached.Page;
        }

        var page = await PageRepository.FindBySlugAsync(slug, kind, includeDetails: true);
        var result = page == null ? null : await BuildPublishedAsync(page, input.Culture);
        await PageCache.SetAsync(key, new CMSPageCacheItem { Stamp = stamp, Found = result != null, Page = result });
        return result;
    }

    public virtual async Task<CmsPublishedPageDto?> GetPageByIdAsync(Guid id, string? culture)
    {
        // Site changes (cultures, default culture) alter URLs and alternates of every page.
        var stamp = await StampService.GetStampAsync(CurrentTenant.Id, CMSCacheBuckets.Page(id))
                    + "|" + await StampService.GetStampAsync(CurrentTenant.Id, CMSCacheBuckets.Site);
        var key = Key($"{CMSCacheBuckets.Page(id)}:{culture}");
        var cached = await PageCache.GetAsync(key);
        if (cached?.Stamp == stamp)
        {
            return cached.Page;
        }

        var page = await PageRepository.FindAsync(id, includeDetails: true);
        var result = page == null ? null : await BuildPublishedAsync(page, culture);
        await PageCache.SetAsync(key, new CMSPageCacheItem { Stamp = stamp, Found = result != null, Page = result });
        return result;
    }

    public virtual async Task<PagedResultDto<CmsPostSummaryDto>> GetPostsAsync(GetPublishedPostsInput input)
    {
        var kind = input.Kind == PageKind.Page ? PageKind.Page : PageKind.Post;
        var skip = Math.Max(0, input.SkipCount);
        var take = Math.Clamp(input.MaxResultCount, 1, 50);
        var stamp = await StampService.GetStampAsync(CurrentTenant.Id, kind == PageKind.Post ? CMSCacheBuckets.Posts : CMSCacheBuckets.Pages)
                    + "|" + await StampService.GetStampAsync(CurrentTenant.Id, CMSCacheBuckets.Site);
        var listing = CmsListingScope.Select(input.Tag, input.Category);
        var key = Key($"list:{kind}:{input.Culture}:{listing.Name}:{listing.CategoryOnly}:{input.ExcludePageId}:{skip}:{take}");
        var cached = await PostCache.GetAsync(key);
        if (cached?.Stamp == stamp)
        {
            return new PagedResultDto<CmsPostSummaryDto>(cached.TotalCount, cached.Items);
        }

        var settings = await SiteSettingsProvider.GetOrCreateAsync();
        var posts = await GetLivePagesAsync(kind);
        if (listing.Name != null)
        {
            var taggedIds = await GetPageIdsByTagAsync(listing.Name, listing.CategoryOnly);
            posts = posts.Where(p => taggedIds.Contains(p.Id)).ToList();
        }

        var items = new List<CmsPostSummaryDto>();
        foreach (var post in posts.Where(p => p.Id != input.ExcludePageId))
        {
            var variant = CmsDeliveryBuilder.SelectVariant(post, input.Culture, publishedOnly: true);
            if (variant == null)
            {
                continue;
            }

            items.Add(new CmsPostSummaryDto
            {
                Id = post.Id,
                Slug = post.Slug,
                Culture = variant.Culture,
                Url = CmsUrls.Page(kind, post.Slug, variant.Culture, settings.DefaultCulture),
                Title = CmsSeedTitles.Localize(L, variant.PublishedTitle ?? variant.Title),
                Excerpt = variant.Excerpt,
                CoverImageUrl = variant.CoverImageFileId.HasValue ? CmsUrls.Media(variant.CoverImageFileId.Value) : null,
                PublishedAt = post.PublishedAt,
                AuthorUserId = post.AuthorUserId
            });
        }

        var ordered = kind == PageKind.Post
            ? items.OrderByDescending(x => x.PublishedAt).ToList()
            : items.OrderBy(x => x.Slug, StringComparer.Ordinal).ToList();
        var pageItems = ordered.Skip(skip).Take(take).ToList();
        foreach (var item in pageItems)
        {
            item.Tags = await Builder.GetTagNamesAsync(item.Id);
        }

        await PostCache.SetAsync(key, new CMSPostListCacheItem { Stamp = stamp, TotalCount = ordered.Count, Items = pageItems });
        return new PagedResultDto<CmsPostSummaryDto>(ordered.Count, pageItems);
    }

    public virtual async Task<List<CmsNavigationItemDto>> GetNavigationAsync(string? culture)
    {
        var stamp = await StampService.GetStampAsync(CurrentTenant.Id, CMSCacheBuckets.Navigation);
        var key = Key($"nav:{culture}");
        var cached = await NavigationCache.GetAsync(key);
        if (cached?.Stamp == stamp)
        {
            return cached.Items;
        }

        var settings = await SiteSettingsProvider.GetOrCreateAsync();
        var now = Clock.Now;
        var pages = await PageRepository.GetFilteredListAsync(
            new PageListFilter { Kind = PageKind.Page, Status = PageStatus.Published, ShowInNavigation = true }, "navigationorder");
        var items = pages
            .Where(p => p.IsLive(now))
            .Select(p => (Page: p, Variant: CmsDeliveryBuilder.SelectVariant(p, culture, publishedOnly: true)))
            .Where(x => x.Variant != null)
            .Select(x => new CmsNavigationItemDto
            {
                PageId = x.Page.Id,
                Title = CmsSeedTitles.Localize(L, x.Variant!.PublishedTitle ?? x.Variant.Title),
                Url = CmsUrls.Page(PageKind.Page, x.Page.Slug, x.Variant.Culture, settings.DefaultCulture),
                Order = x.Page.NavigationOrder
            })
            .ToList();

        await NavigationCache.SetAsync(key, new CMSNavigationCacheItem { Stamp = stamp, Items = items });
        return items;
    }

    public virtual async Task<PagedResultDto<CmsSearchResultDto>> SearchAsync(CmsSearchInput input)
    {
        var query = FoldForSearch(input.Query);
        if (query.Length < 2)
        {
            return new PagedResultDto<CmsSearchResultDto>(0, new List<CmsSearchResultDto>());
        }

        var settings = await SiteSettingsProvider.GetOrCreateAsync();
        var pages = (await GetLivePagesAsync(PageKind.Page)).Concat(await GetLivePagesAsync(PageKind.Post));
        var results = new List<(CmsSearchResultDto Result, bool TitleMatch)>();
        foreach (var page in pages)
        {
            var variant = CmsDeliveryBuilder.SelectVariant(page, input.Culture, publishedOnly: true);
            if (variant == null || variant.NoIndex)
            {
                continue;
            }

            var title = CmsSeedTitles.Localize(L, variant.PublishedTitle ?? variant.Title);
            var text = FoldForSearch(CmsHtml.ToPlainText(variant.PublishedHtml));
            var index = text.IndexOf(query, StringComparison.CurrentCultureIgnoreCase);
            var titleMatch = FoldForSearch(title).Contains(query, StringComparison.CurrentCultureIgnoreCase);
            var excerptMatch = FoldForSearch(variant.Excerpt).Contains(query, StringComparison.CurrentCultureIgnoreCase);
            if (index < 0 && !titleMatch && !excerptMatch)
            {
                continue;
            }

            results.Add((new CmsSearchResultDto
            {
                PageId = page.Id,
                Kind = page.Kind,
                Title = title,
                Url = CmsUrls.Page(page.Kind, page.Slug, variant.Culture, settings.DefaultCulture),
                Snippet = Snippet(text, index, variant.Excerpt),
                PublishedAt = page.PublishedAt
            }, titleMatch));
        }

        var ordered = results
            .OrderByDescending(r => r.TitleMatch)
            .ThenByDescending(r => r.Result.PublishedAt)
            .Select(r => r.Result)
            .ToList();
        return new PagedResultDto<CmsSearchResultDto>(
            ordered.Count,
            ordered.Skip(Math.Max(0, input.SkipCount)).Take(Math.Clamp(input.MaxResultCount, 1, 50)).ToList());
    }

    public virtual async Task<CmsAuthorDto?> GetAuthorAsync(Guid userId)
    {
        var isPublishedAuthor = (await GetLivePagesAsync(PageKind.Post)).Any(p => p.AuthorUserId == userId)
                                || (await GetLivePagesAsync(PageKind.Page)).Any(p => p.AuthorUserId == userId);
        if (!isPublishedAuthor)
        {
            return null;
        }

        var lookup = LazyServiceProvider.LazyGetService<IExternalUserLookupServiceProvider>();
        var user = lookup == null ? null : await lookup.FindByIdAsync(userId);
        if (user == null)
        {
            return null;
        }

        var fullName = $"{user.Name} {user.Surname}".Trim();
        return new CmsAuthorDto { Id = userId, DisplayName = string.IsNullOrWhiteSpace(fullName) ? user.UserName : fullName };
    }

    public virtual async Task<CmsAssetDto?> GetSiteAssetAsync(string hash, string extension)
    {
        var settings = await SiteSettingsProvider.FindAsync();
        if (settings == null || !string.Equals(settings.PublishedHash, hash, StringComparison.Ordinal))
        {
            return null;
        }

        return ToAsset(extension, settings.PublishedCss, settings.PublishedJs, hash);
    }

    public virtual async Task<CmsAssetDto?> GetPageAssetAsync(Guid variantId, string hash, string extension)
    {
        var queryable = await PageRepository.WithDetailsAsync();
        var page = await AsyncExecuter.FirstOrDefaultAsync(queryable.Where(p => p.Variants.Any(v => v.Id == variantId)));
        var variant = page?.Variants.FirstOrDefault(v => v.Id == variantId);
        if (page == null || variant == null || !variant.IsPublished || !page.IsLive(Clock.Now)
            || !string.Equals(variant.PublishedHash, hash, StringComparison.Ordinal))
        {
            return null;
        }

        return ToAsset(extension, variant.PublishedCss, variant.PublishedJs, hash);
    }

    public virtual async Task<CmsPublishedPageDto?> GetSharedPreviewAsync(string token)
    {
        if (string.IsNullOrWhiteSpace(token))
        {
            return null;
        }

        var shareToken = await ShareTokenRepository.FindByHashAsync(CmsPreviewShareAppService.HashToken(token.Trim()));
        if (shareToken == null || !shareToken.IsValid(Clock.Now))
        {
            return null;
        }

        var page = await PageRepository.FindAsync(shareToken.PageId, includeDetails: true);
        var variant = page?.FindVariant(shareToken.Culture);
        if (page == null || variant == null)
        {
            return null;
        }

        return await Builder.BuildPageAsync(page, variant, await SiteSettingsProvider.GetOrCreateAsync(), draft: true);
    }

    public virtual async Task<string> GetContentVersionAsync()
    {
        var stamps = new List<string>();
        foreach (var bucket in new[]
        {
            CMSCacheBuckets.Site,
            CMSCacheBuckets.Pages,
            CMSCacheBuckets.Posts,
            CMSCacheBuckets.Navigation,
            CMSCacheBuckets.Tags,
            CMSCacheBuckets.Sitemap,
            CMSCacheBuckets.Robots
        })
        {
            stamps.Add(await StampService.GetStampAsync(CurrentTenant.Id, bucket));
        }

        stamps.Add(await IdentityProvider.GetFingerprintAsync());
        var boundaries = await PageRepository.GetScheduleBoundariesAsync();
        stamps.Add(CmsScheduleFreshness.EpochToken(Clock.Now, boundaries));
        return CmsHtml.Hash(stamps.ToArray());
    }

    protected virtual async Task<CmsPublishedPageDto?> BuildPublishedAsync(Page page, string? culture)
    {
        if (!page.IsLive(Clock.Now))
        {
            return null;
        }

        var variant = CmsDeliveryBuilder.SelectVariant(page, culture, publishedOnly: true);
        return variant == null ? null : await Builder.BuildPageAsync(page, variant, await SiteSettingsProvider.GetOrCreateAsync(), draft: false);
    }

    protected virtual async Task<List<Page>> GetLivePagesAsync(PageKind kind)
    {
        var now = Clock.Now;
        var pages = await PageRepository.GetFilteredListAsync(new PageListFilter { Kind = kind, Status = PageStatus.Published, IsSectionTemplate = false }, "publishedat desc");
        return pages.Where(p => p.IsLive(now)).ToList();
    }

    protected virtual async Task<HashSet<Guid>> GetPageIdsByTagAsync(string tagName, bool categoryOnly = false)
    {
        var normalized = tagName.Trim().ToUpperInvariant();
        var tag = categoryOnly
            ? await TagRepository.FindByNameAsync(CMSConsts.CategoryTagScope, normalized, CurrentTenant.Id)
            : await TagRepository.FindByNameAsync(CMSConsts.TagScope, normalized, CurrentTenant.Id)
              ?? await TagRepository.FindByNameAsync(CMSConsts.CategoryTagScope, normalized, CurrentTenant.Id);
        if (tag == null)
        {
            return new HashSet<Guid>();
        }

        var links = await TagLinkRepository.GetListByTagAsync(tag.Id, CurrentTenant.Id);
        return links.Where(l => l.EntityType == CMSConsts.TagLinkEntityType).Select(l => l.EntityId).ToHashSet();
    }

    protected virtual string Key(string suffix) => $"{CurrentTenant.Id?.ToString("N") ?? "host"}:{suffix}";

    protected static string SelectIdentityCulture(CmsSiteDto site)
    {
        var current = CultureInfo.CurrentUICulture.Name;
        var match = site.Cultures.FirstOrDefault(culture => string.Equals(culture.Name, current, StringComparison.OrdinalIgnoreCase))
                    ?? site.Cultures.FirstOrDefault(culture => current.StartsWith(culture.Name + "-", StringComparison.OrdinalIgnoreCase));
        return match?.Name ?? site.DefaultCulture;
    }

    protected static CmsAssetDto? ToAsset(string extension, string? css, string? js, string hash)
    {
        return extension.ToLowerInvariant() switch
        {
            "css" when !string.IsNullOrWhiteSpace(css) => new CmsAssetDto { Content = css!, ContentType = "text/css; charset=utf-8", Hash = hash },
            "js" when !string.IsNullOrWhiteSpace(js) => new CmsAssetDto { Content = js!, ContentType = "text/javascript; charset=utf-8", Hash = hash },
            _ => null
        };
    }

    /// <summary>Persian-aware folding (Arabic Yeh/Kaf, tatweel, bidi controls); the half-space matches a space.</summary>
    protected static string FoldForSearch(string? text) =>
        PersianTextNormalizer.Normalize(text).Replace('\u200C', ' ').Replace('\n', ' ');

    protected static string Snippet(string text, int index, string? fallback)
    {
        if (index < 0)
        {
            return fallback ?? (text.Length > 200 ? text[..200] + "…" : text);
        }

        var start = Math.Max(0, index - 80);
        var length = Math.Min(200, text.Length - start);
        return (start > 0 ? "…" : string.Empty) + text.Substring(start, length) + (start + length < text.Length ? "…" : string.Empty);
    }
}
