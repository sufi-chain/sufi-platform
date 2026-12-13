using SufiChain.SufiPlatform.SufiCMS.Seo;

namespace SufiChain.SufiPlatform.SufiCMS.Delivery;

public enum CmsDeliveryResolutionKind
{
    Page = 0,
    Post = 1,
    BlogArchive = 2,
    Category = 3,
    Search = 4,
    Redirect = 5,
    NotFound = 6,
    Gone = 7,

    /// <summary>Outside the CMS public site. <see cref="CmsDeliveryResolutionDto.Delegate"/> tells batch B where it goes.</summary>
    NotCms = 8
}

public static class CmsDeliveryDelegates
{
    /// <summary>Batch B serves the public knowledge-base layout (#558) for this path.</summary>
    public const string KnowledgeBase = "kb";

    /// <summary>Batch B sends this path to the console. This API does not redirect.</summary>
    public const string Console = "console";
}

public class CmsDeliveryResolveInput
{
    public string? Host { get; set; }
    public string? Path { get; set; }
    public string? Culture { get; set; }
    public string? Query { get; set; }
    public int SkipCount { get; set; }
    public int MaxResultCount { get; set; } = 10;
}

public class CmsDeliveryListingDto
{
    public string? Category { get; set; }
    public string? Query { get; set; }
    public int SkipCount { get; set; }
    public int MaxResultCount { get; set; }
    public long TotalCount { get; set; }
    public List<CmsPostSummaryDto> Items { get; set; } = new List<CmsPostSummaryDto>();
}

public class CmsDeliveryResolutionDto
{
    public CmsDeliveryResolutionKind Kind { get; set; }
    public int StatusCode { get; set; }
    public string Path { get; set; } = "/";
    public string Culture { get; set; } = string.Empty;
    public bool IsRightToLeft { get; set; }
    public string? RequestedHost { get; set; }
    public Guid? TenantId { get; set; }

    /// <summary>rc.1 always resolves the current tenant. Host switching is left for a later batch.</summary>
    public bool UsesHostTenant { get; set; } = true;

    /// <summary>False when <see cref="CmsSiteDto.PublicHosts"/> is set and the request host is not in it. Content is still returned.</summary>
    public bool PublicHostMatched { get; set; } = true;

    public string? Delegate { get; set; }
    public bool IsBuiltIn { get; set; }
    public CmsPublishedPageDto? Page { get; set; }
    public PublicRedirectRuleDto? Redirect { get; set; }
    public CmsDeliveryListingDto? Listing { get; set; }
}

public class CmsDeliveryThemeDto
{
    /// <summary>Published design tokens. SufiCMS has no separate theme aggregate.</summary>
    public string DesignTokens { get; set; } = "{}";
    public string? CssUrl { get; set; }
    public string? JsUrl { get; set; }
    public List<string> ExternalStylesheets { get; set; } = new List<string>();
    public List<string> ExternalScripts { get; set; } = new List<string>();
    public string? PublishedHash { get; set; }
}

public class CmsDeliveryLayoutDto
{
    public Guid Id { get; set; }
    public string Slug { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Culture { get; set; } = string.Empty;
    public string Html { get; set; } = string.Empty;
    public string? Css { get; set; }
}

public class CmsDeliveryMenuNodeDto
{
    public Guid Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Url { get; set; }
    public int Order { get; set; }
    public bool OpenInNewTab { get; set; }
    public List<CmsDeliveryMenuNodeDto> Children { get; set; } = new List<CmsDeliveryMenuNodeDto>();
}

public class CmsDeliveryBundleDto
{
    public string Stamp { get; set; } = string.Empty;
    public string Culture { get; set; } = string.Empty;
    public bool IsRightToLeft { get; set; }
    public CmsSiteDto Site { get; set; } = new CmsSiteDto();
    public CmsDeliveryThemeDto Theme { get; set; } = new CmsDeliveryThemeDto();
    public CmsPublishedPageDto? Header { get; set; }
    public CmsPublishedPageDto? Footer { get; set; }
    public CmsPublishedPageDto? NotFoundPage { get; set; }
    public CmsPublishedPageDto? ErrorPage { get; set; }
    public List<CmsDeliveryLayoutDto> Layouts { get; set; } = new List<CmsDeliveryLayoutDto>();
    public List<CmsDeliveryMenuNodeDto> Menu { get; set; } = new List<CmsDeliveryMenuNodeDto>();
    public List<CmsNavigationItemDto> Navigation { get; set; } = new List<CmsNavigationItemDto>();
    public List<string> PublicHosts { get; set; } = new List<string>();
    public Dictionary<string, CmsSiteIdentityDto> Identities { get; set; } = new Dictionary<string, CmsSiteIdentityDto>();
}

public class CmsDeliveryStampDto
{
    public string Stamp { get; set; } = string.Empty;

    /// <summary>Next scheduled publish or expiry. Cache-Control max-age must not pass this instant.</summary>
    public DateTime? NextScheduleBoundary { get; set; }

    /// <summary>Existing publish webhooks. Batch B purges when it receives one of these events.</summary>
    public List<string> PurgeWebhookEvents { get; set; } = new List<string>();
}

public class CmsDeliveryRobotsDto
{
    public string Host { get; set; } = string.Empty;
    public string Environment { get; set; } = string.Empty;
    public string Body { get; set; } = string.Empty;
    public bool NoIndex { get; set; }
}

public class CmsDeliverySitemapDto
{
    public string? Host { get; set; }
    public List<SitemapUrlDto> Urls { get; set; } = new List<SitemapUrlDto>();
}

public interface ICmsDeliveryAppService : Volo.Abp.Application.Services.IApplicationService
{
    Task<CmsDeliveryResolutionDto> ResolveAsync(CmsDeliveryResolveInput input);
    Task<CmsDeliveryBundleDto> GetBundleAsync(string? culture, string? host = null);
    Task<CmsDeliveryStampDto> GetStampAsync(string? host = null);
    Task<CmsDeliveryRobotsDto> GetRobotsAsync(string? host, string? environmentName);
    Task<CmsDeliverySitemapDto> GetSitemapAsync(string? host);
}
