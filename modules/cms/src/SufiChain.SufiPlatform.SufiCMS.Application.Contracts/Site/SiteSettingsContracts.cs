using SufiChain.SufiPlatform.Application.Dtos;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Threading.Tasks;
using Volo.Abp.Application.Services;

namespace SufiChain.SufiPlatform.SufiCMS.Site
{
    public class SiteSettingsDto : FullAuditedEntityDto<Guid>
    {
        public string? DraftCss { get; set; }
        public string? DraftJs { get; set; }
        public string? PublishedCss { get; set; }
        public string? PublishedJs { get; set; }
        public string? PublishedHash { get; set; }
        public DateTime? PublishedAt { get; set; }
        public bool HasUnpublishedAssets { get; set; }
        public List<string> ExternalStylesheetUrls { get; set; } = new List<string>();
        public List<string> ExternalScriptUrls { get; set; } = new List<string>();
        public Guid? HeaderPartialId { get; set; }
        public Guid? FooterPartialId { get; set; }
        public Guid? NavigationMenuId { get; set; }
        public string DesignTokens { get; set; } = "{}";
        public string? DesignNotes { get; set; }
        public bool AllowPageLevelStyles { get; set; }
        public string DefaultCulture { get; set; } = string.Empty;
        public List<CmsCultureDto> EnabledCultures { get; set; } = new List<CmsCultureDto>();
        public Guid? NotFoundPageId { get; set; }
        public Guid? ErrorPageId { get; set; }
        public bool CookieConsentEnabled { get; set; }
        public List<string> DeliveryCorsOrigins { get; set; } = new List<string>();
        public List<string> PublicHosts { get; set; } = new List<string>();
        public int SharePreviewTtlHours { get; set; }
        public bool OnboardingCompleted { get; set; }
    }

    public class CmsCultureDto
    {
        public string Name { get; set; } = string.Empty;
        public string DisplayName { get; set; } = string.Empty;
        public bool IsRightToLeft { get; set; }
    }

    public class UpdateSiteAssetsDto
    {
        [StringLength(CMSConsts.MaxCssLength)]
        public string? Css { get; set; }

        [StringLength(CMSConsts.MaxJsLength)]
        public string? Js { get; set; }

        public List<string> ExternalStylesheetUrls { get; set; } = new List<string>();
        public List<string> ExternalScriptUrls { get; set; } = new List<string>();
    }

    public class UpdateDesignSystemDto
    {
        [Required]
        [StringLength(CMSConsts.MaxDesignTokensLength)]
        public string DesignTokens { get; set; } = "{}";

        [StringLength(CMSConsts.MaxDesignNotesLength)]
        public string? DesignNotes { get; set; }

        public bool AllowPageLevelStyles { get; set; }
    }

    public class UpdateSiteLayoutDto
    {
        public Guid? HeaderPartialId { get; set; }
        public Guid? FooterPartialId { get; set; }
        public Guid? NavigationMenuId { get; set; }
    }

    public class UpdateSiteCulturesDto
    {
        [Required]
        public string DefaultCulture { get; set; } = string.Empty;

        public List<string> EnabledCultures { get; set; } = new List<string>();
    }

    public class UpdateSiteGeneralDto
    {
        public Guid? NavigationMenuId { get; set; }
        public Guid? NotFoundPageId { get; set; }
        public Guid? ErrorPageId { get; set; }
        public bool CookieConsentEnabled { get; set; }
        public List<string> DeliveryCorsOrigins { get; set; } = new List<string>();

        /// <summary>Null leaves the stored public hosts unchanged.</summary>
        public List<string>? PublicHosts { get; set; }

        [Range(1, 720)]
        public int SharePreviewTtlHours { get; set; } = CMSConsts.DefaultSharePreviewTtlHours;
    }

    public class CmsAiUsageDto
    {
        public long ImageGenerationsThisMonth { get; set; }
        public int MaxImageGenerationsPerMonth { get; set; }
        public long PageGenerationsToday { get; set; }
        public int MaxPageGenerationsPerDay { get; set; }
        public long PageCount { get; set; }
        public int MaxPages { get; set; }
    }

    public interface ISiteSettingsAppService : IApplicationService
    {
        Task<SiteSettingsDto> GetAsync();
        Task<List<CmsCultureDto>> GetAvailableCulturesAsync();
        Task<SiteSettingsDto> UpdateAssetsAsync(UpdateSiteAssetsDto input);
        Task<SiteSettingsDto> PublishAssetsAsync();
        Task<SiteSettingsDto> DiscardAssetsDraftAsync();
        Task<SiteSettingsDto> UpdateDesignSystemAsync(UpdateDesignSystemDto input);
        Task<SiteSettingsDto> UpdateLayoutAsync(UpdateSiteLayoutDto input);
        Task<SiteSettingsDto> UpdateCulturesAsync(UpdateSiteCulturesDto input);
        Task<SiteSettingsDto> UpdateGeneralAsync(UpdateSiteGeneralDto input);
        Task<CmsAiUsageDto> GetAiUsageAsync();
        Task CompleteOnboardingAsync();
    }

    public class BlogIndexCultureDto
    {
        [Required]
        public string Culture { get; set; } = string.Empty;

        [Required]
        [StringLength(CMSConsts.MaxTitleLength)]
        public string Title { get; set; } = string.Empty;

        [Required]
        [StringLength(CMSConsts.MaxMetaDescriptionLength)]
        public string Description { get; set; } = string.Empty;
    }

    public class UpdateBlogIndexDto
    {
        [Required]
        public List<BlogIndexCultureDto> Cultures { get; set; } = new List<BlogIndexCultureDto>();
    }

    public interface IBlogIndexAppService : IApplicationService
    {
        Task<List<BlogIndexCultureDto>> GetAsync();
        Task<List<BlogIndexCultureDto>> UpdateAsync(UpdateBlogIndexDto input);
    }
}
