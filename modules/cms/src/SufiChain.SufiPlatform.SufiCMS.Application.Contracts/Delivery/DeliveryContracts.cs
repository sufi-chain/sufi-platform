using SufiChain.SufiPlatform.Application.Dtos;
using SufiChain.SufiPlatform.SufiCMS.Site;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Volo.Abp.Application.Services;

namespace SufiChain.SufiPlatform.SufiCMS.Delivery
{
    /// <summary>Published site configuration used by SSR and the headless delivery API.</summary>
    public class CmsSiteDto
    {
        public string DefaultCulture { get; set; } = string.Empty;
        public List<CmsCultureDto> Cultures { get; set; } = new List<CmsCultureDto>();
        public string DesignTokens { get; set; } = "{}";
        public string? CssUrl { get; set; }
        public string? JsUrl { get; set; }
        public List<string> ExternalStylesheets { get; set; } = new List<string>();
        public List<string> ExternalScripts { get; set; } = new List<string>();
        public Guid? HeaderPartialId { get; set; }
        public Guid? FooterPartialId { get; set; }
        public Guid? NavigationMenuId { get; set; }
        public Guid? NotFoundPageId { get; set; }
        public Guid? ErrorPageId { get; set; }
        public bool CookieConsentEnabled { get; set; }
        public string? PublishedHash { get; set; }
        public List<string> DeliveryCorsOrigins { get; set; } = new List<string>();

        /// <summary>Public host names. Empty means the host tenant answers every host (rc.1).</summary>
        public List<string> PublicHosts { get; set; } = new List<string>();

        /// <summary>Site identity from Branding; filled per request and never cached with the site.</summary>
        public CmsSiteIdentityDto Identity { get; set; } = new CmsSiteIdentityDto();

        /// <summary>
        /// Visitor-chat launcher on the public root. Filled per request after the site cache is copied.
        /// </summary>
        public bool VisitorChatLauncher { get; set; }

        /// <summary>
        /// <c>SufiCMS.Engagement</c> for the host or tenant that served this site. Filled per request, not cached.
        /// </summary>
        public bool EngagementEnabled { get; set; }

        /// <summary>
        /// True when published site code or an external script already loads livechat-widget.js.
        /// The built-in launcher stays off in that case. Not a stored column.
        /// </summary>
        public bool EmbedsLiveChatWidget { get; set; }
    }

    public class CmsSiteIdentityDto
    {
        public string Name { get; set; } = string.Empty;
        public string? LogoUrl { get; set; }
        public string? LogoReverseUrl { get; set; }
        public string? FaviconUrl { get; set; }
        public string? Copyright { get; set; }
        public string? ThemeColor { get; set; }

        /// <summary>Culture this identity was resolved for.</summary>
        public string Culture { get; set; } = string.Empty;

        /// <summary>True when the requested culture had no name or logo and the site default culture supplied it.</summary>
        public bool UsedDefaultCultureFallback { get; set; }
    }

    public class CmsAlternateDto
    {
        public string Culture { get; set; } = string.Empty;
        public string Url { get; set; } = string.Empty;
    }

    public class CmsPublishedPageDto
    {
        public Guid Id { get; set; }
        public Guid VariantId { get; set; }
        public PageKind Kind { get; set; }
        public string Slug { get; set; } = string.Empty;
        public string Culture { get; set; } = string.Empty;
        public bool IsRightToLeft { get; set; }
        public string Url { get; set; } = string.Empty;
        public string Title { get; set; } = string.Empty;
        public string? Excerpt { get; set; }
        public string Html { get; set; } = string.Empty;
        public string? Css { get; set; }
        public string? Js { get; set; }
        public string? CssUrl { get; set; }
        public string? JsUrl { get; set; }
        public string? Hash { get; set; }
        public DateTime? PublishedAt { get; set; }
        public DateTime? LastModifiedAt { get; set; }
        public Guid? AuthorUserId { get; set; }
        public Guid? TemplateId { get; set; }
        public Guid? CoverImageFileId { get; set; }
        public string? CoverImageUrl { get; set; }
        public string? MetaTitle { get; set; }
        public string? MetaDescription { get; set; }
        public string? OgImageUrl { get; set; }
        public string? CanonicalUrl { get; set; }
        public bool NoIndex { get; set; }

        /// <summary>When false, the HTML trail stays on the page for search engines and is not shown.</summary>
        public bool ShowBreadcrumb { get; set; }

        /// <summary>When the page stops being current. Absent when the page does not expire.</summary>
        public DateTime? ExpiresAt { get; set; }

        public List<CmsAlternateDto> Alternates { get; set; } = new List<CmsAlternateDto>();
        public List<string> Tags { get; set; } = new List<string>();

        /// <summary>True when draft content is served (admin preview or share link).</summary>
        public bool IsPreview { get; set; }

        /// <summary><c>&lt;cms-block&gt;</c> references left in <see cref="Html"/> (delivery API only).</summary>
        public List<SufiChain.SufiPlatform.SufiCMS.Blocks.CmsBlockReferenceDto> Blocks { get; set; } = new List<SufiChain.SufiPlatform.SufiCMS.Blocks.CmsBlockReferenceDto>();
    }

    public class CmsPostSummaryDto
    {
        public Guid Id { get; set; }
        public string Slug { get; set; } = string.Empty;
        public string Culture { get; set; } = string.Empty;
        public string Url { get; set; } = string.Empty;
        public string Title { get; set; } = string.Empty;
        public string? Excerpt { get; set; }
        public string? CoverImageUrl { get; set; }
        public DateTime? PublishedAt { get; set; }
        public Guid? AuthorUserId { get; set; }
        public List<string> Tags { get; set; } = new List<string>();
    }

    /// <summary>Public author identity; never includes contact details.</summary>
    public class CmsAuthorDto
    {
        public Guid Id { get; set; }
        public string DisplayName { get; set; } = string.Empty;
    }

    public class CmsNavigationItemDto
    {
        public Guid PageId { get; set; }
        public string Title { get; set; } = string.Empty;
        public string Url { get; set; } = string.Empty;
        public int Order { get; set; }
    }

    public class CmsSearchResultDto
    {
        public Guid PageId { get; set; }
        public PageKind Kind { get; set; }
        public string Title { get; set; } = string.Empty;
        public string Url { get; set; } = string.Empty;
        public string Snippet { get; set; } = string.Empty;
        public DateTime? PublishedAt { get; set; }
    }

    public class GetPublishedPageInput
    {
        public string Slug { get; set; } = string.Empty;
        public PageKind? Kind { get; set; }
        public string? Culture { get; set; }
    }

    public class GetPublishedPostsInput
    {
        /// <summary><see cref="PageKind.Post"/> (default) or <see cref="PageKind.Page"/>; other kinds are never listed.</summary>
        public PageKind Kind { get; set; } = PageKind.Post;
        public string? Culture { get; set; }
        public string? Tag { get; set; }

        /// <summary>Category tag name (<c>suficms-category</c>). When set, <see cref="Tag"/> is ignored.</summary>
        public string? Category { get; set; }

        public Guid? ExcludePageId { get; set; }
        public int SkipCount { get; set; }
        public int MaxResultCount { get; set; } = 10;
    }

    public class CmsSearchInput
    {
        public string Query { get; set; } = string.Empty;
        public string? Culture { get; set; }
        public int SkipCount { get; set; }
        public int MaxResultCount { get; set; } = 10;
    }

    public class CmsAssetDto
    {
        public string Content { get; set; } = string.Empty;
        public string ContentType { get; set; } = "text/css";
        public string Hash { get; set; } = string.Empty;
    }

    /// <summary>
    /// Anonymous, published-only reads. Used by static SSR and the delivery API.
    /// </summary>
    public interface IPublicCmsAppService : IApplicationService
    {
        Task<CmsSiteDto> GetSiteAsync();
        Task<CmsPublishedPageDto?> GetPageAsync(GetPublishedPageInput input);
        Task<CmsPublishedPageDto?> GetPageByIdAsync(Guid id, string? culture);
        Task<PagedResultDto<CmsPostSummaryDto>> GetPostsAsync(GetPublishedPostsInput input);
        Task<List<CmsNavigationItemDto>> GetNavigationAsync(string? culture);
        Task<PagedResultDto<CmsSearchResultDto>> SearchAsync(CmsSearchInput input);

        /// <summary>Only users who authored a live page or post are resolved.</summary>
        Task<CmsAuthorDto?> GetAuthorAsync(Guid userId);

        Task<CmsAssetDto?> GetSiteAssetAsync(string hash, string extension);
        Task<CmsAssetDto?> GetPageAssetAsync(Guid variantId, string hash, string extension);

        /// <summary>Draft content for a valid, unexpired share token.</summary>
        Task<CmsPublishedPageDto?> GetSharedPreviewAsync(string token);

        /// <summary>Changes whenever published site, page, post, navigation or tag content changes (output-cache vary key).</summary>
        Task<string> GetContentVersionAsync();
    }

    /// <summary>
    /// Draft reads for authenticated editors (admin preview) and preview-scope delivery clients.
    /// </summary>
    public interface ICmsPreviewAppService : IApplicationService
    {
        Task<CmsPublishedPageDto> GetDraftAsync(Guid pageId, string? culture);
        Task<CmsPublishedPageDto?> GetDraftBySlugAsync(GetPublishedPageInput input);
        Task<CmsSiteDto> GetDraftSiteAsync();
        Task<string?> GetDraftSiteCssAsync();
        Task<string?> GetDraftSiteJsAsync();
    }
}
