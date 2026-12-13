using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Caching.Distributed;
using SufiChain.SufiPlatform.Application.Services;
using SufiChain.SufiPlatform.SufiCMS.Caching;
using SufiChain.SufiPlatform.SufiCMS.Localization;
using SufiChain.SufiPlatform.SufiCMS.Pages;
using SufiChain.SufiPlatform.SufiCMS.Site;
using Volo.Abp.Caching;

namespace SufiChain.SufiPlatform.SufiCMS.Seo;

[AllowAnonymous]
public class PublicSeoAppService : SufiApplicationService, IPublicSeoAppService
{
    protected IRobotsTxtRepository RobotsRepository { get; }
    protected IRedirectRuleRepository RedirectRepository { get; }
    protected IPageRepository PageRepository { get; }
    protected CmsSiteSettingsProvider SiteSettingsProvider { get; }
    protected IDistributedCache<CMSSeoCacheItem> Cache { get; }
    protected ICMSCacheStampService StampService { get; }

    public PublicSeoAppService(
        IRobotsTxtRepository robotsRepository,
        IRedirectRuleRepository redirectRepository,
        IPageRepository pageRepository,
        CmsSiteSettingsProvider siteSettingsProvider,
        IDistributedCache<CMSSeoCacheItem> cache,
        ICMSCacheStampService stampService)
    {
        RobotsRepository = robotsRepository;
        RedirectRepository = redirectRepository;
        PageRepository = pageRepository;
        SiteSettingsProvider = siteSettingsProvider;
        Cache = cache;
        StampService = stampService;
        LocalizationResource = typeof(SufiCMSResource);
        ObjectMapperContext = typeof(SufiCMSApplicationModule);
    }

    public virtual async Task<RobotsTxtDto> GetRobotsAsync()
    {
        var stamp = await StampService.GetStampAsync(CurrentTenant.Id, CMSCacheBuckets.Robots);
        var key = Key(CMSCacheBuckets.Robots);
        var cached = await Cache.GetAsync(key);
        if (cached?.Stamp == stamp && cached.Robots != null)
        {
            return cached.Robots;
        }

        var robots = await RobotsRepository.GetAsync(CurrentTenant.Id);
        var dto = robots == null
            ? new RobotsTxtDto { Body = SeoAppService.DefaultRobotsBody, IsSystem = true }
            : ObjectMapper.Map<RobotsTxt, RobotsTxtDto>(robots);
        await Cache.SetAsync(key, new CMSSeoCacheItem { Stamp = stamp, Robots = dto }, CreateCacheOptions());
        return dto;
    }

    public virtual async Task<PublicRedirectRuleDto?> FindRedirectAsync(string fromPath)
    {
        var bucket = CMSCacheBuckets.Redirect(fromPath);
        var stamp = await StampService.GetStampAsync(CurrentTenant.Id, bucket);
        var key = Key(bucket);
        var cached = await Cache.GetAsync(key);
        if (cached?.Stamp == stamp)
        {
            return cached.Redirect;
        }

        var rule = await RedirectRepository.FindByFromPathAsync(fromPath, CurrentTenant.Id);
        var dto = rule is null || !IsRuleCurrentlyActive(rule) ? null : new PublicRedirectRuleDto
        {
            FromPath = rule.FromPath,
            ToPath = rule.ToPath,
            Type = rule.Type
        };
        await Cache.SetAsync(key, new CMSSeoCacheItem { Stamp = stamp, Redirect = dto }, CreateCacheOptions());
        return dto;
    }

    public virtual Task<List<SitemapUrlDto>> GetSitemapAsync() => GetSitemapCoreAsync();

    public virtual Task<List<SitemapUrlDto>> GetDeliverySitemapAsync() => GetSitemapCoreAsync();

    protected virtual async Task<List<SitemapUrlDto>> GetSitemapCoreAsync()
    {
        var stamp = await StampService.GetStampAsync(CurrentTenant.Id, CMSCacheBuckets.Sitemap);
        var key = Key(CMSCacheBuckets.Sitemap);
        var cached = await Cache.GetAsync(key);
        if (cached?.Stamp == stamp && cached.Sitemap != null)
        {
            return cached.Sitemap;
        }

        var settings = await SiteSettingsProvider.GetOrCreateAsync();
        var now = Clock.Now;
        var redirectPaths = await ActiveRedirectPathsAsync(now);
        var pages = (await PageRepository.GetFilteredListAsync(new PageListFilter { Kind = PageKind.Page, Status = PageStatus.Published, IsSectionTemplate = false }))
            .Concat(await PageRepository.GetFilteredListAsync(new PageListFilter { Kind = PageKind.Post, Status = PageStatus.Published }))
            .Where(p => p.IsLive(now) && !string.Equals(p.Slug, CMSConsts.NotFoundSlug, StringComparison.Ordinal));

        var urls = new List<SitemapUrlDto>();
        var sawBlogIndex = false;
        foreach (var page in pages)
        {
            if (page.Kind == PageKind.Page && string.Equals(page.Slug, CMSConsts.SearchSlug, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            if (CmsBlogIndex.IsPage(page.Kind, page.Slug))
            {
                sawBlogIndex = true;
            }

            var published = page.Variants
                .Where(v => v.IsPublished && settings.IsCultureEnabled(v.Culture) && !v.NoIndexFor(draft: false))
                .ToList();
            var listed = new List<(PageVariant Variant, string Location)>();
            foreach (var variant in published.Where(v => string.IsNullOrWhiteSpace(v.CanonicalUrl)))
            {
                var location = CmsUrls.Page(page.Kind, page.Slug, variant.Culture, settings.DefaultCulture);
                if (!CmsSitemapInclusion.Include(location, noIndex: false, page.ExpiresAt, now, redirectPaths))
                {
                    continue;
                }

                listed.Add((variant, location));
            }

            if (listed.Count == 0)
            {
                continue;
            }

            var alternates = CmsSitemapAlternates.WithXDefault(
                listed
                    .Select(item => new SitemapAlternateDto { Culture = item.Variant.Culture, Location = item.Location })
                    .ToList(),
                settings.DefaultCulture);

            foreach (var (variant, location) in listed)
            {
                var isHome = page.Kind == PageKind.Page && page.Slug == CMSConsts.HomeSlug;
                var isBlogIndex = CmsBlogIndex.IsPage(page.Kind, page.Slug);
                urls.Add(new SitemapUrlDto
                {
                    Location = location,
                    LastModified = variant.PublishedAt ?? page.PublishedAt,
                    Priority = isHome ? 1.0 : isBlogIndex ? 0.7 : page.Kind == PageKind.Post ? 0.6 : 0.8,
                    ChangeFrequency = page.Kind == PageKind.Post ? "monthly" : "weekly",
                    Culture = variant.Culture,
                    NoIndex = false,
                    ExpiresAt = page.ExpiresAt,
                    Alternates = alternates.Count > 1 ? alternates : new List<SitemapAlternateDto>()
                });
            }
        }

        if (!sawBlogIndex)
        {
            var blogUrls = CmsBlogIndexSitemap.Create(settings.DefaultCulture, settings.GetEnabledCultures())
                .Where(entry => CmsSitemapInclusion.Include(entry.Location, entry.NoIndex, entry.ExpiresAt, now, redirectPaths))
                .ToList();
            if (blogUrls.Count > 0)
            {
                var alternates = CmsSitemapAlternates.WithXDefault(
                    blogUrls.Select(entry => new SitemapAlternateDto { Culture = entry.Culture ?? string.Empty, Location = entry.Location }).ToList(),
                    settings.DefaultCulture);
                foreach (var entry in blogUrls)
                {
                    entry.Alternates = alternates.Count > 1 ? alternates : new List<SitemapAlternateDto>();
                    urls.Add(entry);
                }
            }
        }

        var sitemap = urls.OrderBy(x => x.Location, StringComparer.Ordinal).ToList();
        await Cache.SetAsync(key, new CMSSeoCacheItem { Stamp = stamp, Sitemap = sitemap }, CreateCacheOptions());
        return sitemap;
    }

    protected virtual async Task<HashSet<string>> ActiveRedirectPathsAsync(DateTime now)
    {
        var paths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var rule in await RedirectRepository.GetListAsync())
        {
            if (!rule.IsActive)
            {
                continue;
            }

            if ((rule.StartsAt.HasValue && rule.StartsAt.Value > now) || (rule.EndsAt.HasValue && rule.EndsAt.Value < now))
            {
                continue;
            }

            paths.Add(CmsSearchPaths.Normalize(rule.FromPath));
        }

        return paths;
    }

    protected virtual bool IsRuleCurrentlyActive(RedirectRule rule)
    {
        if (!rule.IsActive)
        {
            return false;
        }

        var now = Clock.Now;
        return (!rule.StartsAt.HasValue || rule.StartsAt.Value <= now)
            && (!rule.EndsAt.HasValue || rule.EndsAt.Value >= now);
    }

    protected virtual string Key(string bucket) => $"{CurrentTenant.Id?.ToString("N") ?? "host"}:{bucket}";

    protected virtual DistributedCacheEntryOptions CreateCacheOptions() => new()
    {
        SlidingExpiration = TimeSpan.FromMinutes(30)
    };
}
