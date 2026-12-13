using SufiChain.SufiPlatform.Application.Dtos;
using SufiChain.SufiPlatform.SufiCMS.Delivery;
using SufiChain.SufiPlatform.SufiCMS.Engagement;
using SufiChain.SufiPlatform.SufiCMS.Seo;
using Volo.Abp.Caching;

namespace SufiChain.SufiPlatform.SufiCMS.Caching;

[CacheName("SufiCMS.Site")]
public class CMSSiteCacheItem
{
    public string Stamp { get; set; } = string.Empty;
    public CmsSiteDto Site { get; set; } = new();
}

[CacheName("SufiCMS.Page")]
public class CMSPageCacheItem
{
    public string Stamp { get; set; } = string.Empty;
    public bool Found { get; set; }
    public CmsPublishedPageDto? Page { get; set; }
}

[CacheName("SufiCMS.Posts")]
public class CMSPostListCacheItem
{
    public string Stamp { get; set; } = string.Empty;
    public long TotalCount { get; set; }
    public List<CmsPostSummaryDto> Items { get; set; } = new();
}

[CacheName("SufiCMS.Navigation")]
public class CMSNavigationCacheItem
{
    public string Stamp { get; set; } = string.Empty;
    public List<CmsNavigationItemDto> Items { get; set; } = new();
}

[CacheName("SufiCMS.Seo")]
public class CMSSeoCacheItem
{
    public string Stamp { get; set; } = string.Empty;
    public RobotsTxtDto? Robots { get; set; }
    public PublicRedirectRuleDto? Redirect { get; set; }
    public List<SitemapUrlDto>? Sitemap { get; set; }
}

[CacheName("SufiCMS.Engagement")]
public class CMSEngagementCacheItem
{
    public string Stamp { get; set; } = string.Empty;
    public EngagementSummaryDto Summary { get; set; } = new();
}
