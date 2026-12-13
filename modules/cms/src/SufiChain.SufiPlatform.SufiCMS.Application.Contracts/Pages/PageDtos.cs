using SufiChain.SufiPlatform.Application.Dtos;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace SufiChain.SufiPlatform.SufiCMS.Pages
{
    public class PageDto : FullAuditedEntityDto<Guid>
    {
        public Guid? TenantId { get; set; }
        public PageKind Kind { get; set; }
        public string Slug { get; set; } = string.Empty;
        public PageStatus Status { get; set; }
        public DateTime? PublishedAt { get; set; }
        public DateTime? ScheduledAt { get; set; }
        public DateTime? ExpiresAt { get; set; }
        public Guid? AuthorUserId { get; set; }
        public string DefaultCulture { get; set; } = string.Empty;
        public Guid? TemplateId { get; set; }
        public bool IsSectionTemplate { get; set; }
        public bool ShowInNavigation { get; set; }
        public int NavigationOrder { get; set; }

        /// <summary>When false, the public breadcrumb stays in the page for search engines and is not shown.</summary>
        public bool ShowBreadcrumb { get; set; }
        public Guid? EditLockUserId { get; set; }
        public DateTime? EditLockExpiresAt { get; set; }
        public List<PageVariantDto> Variants { get; set; } = new List<PageVariantDto>();
    }

    public class PageVariantDto : EntityDto<Guid>
    {
        public string Culture { get; set; } = string.Empty;
        public bool IsRightToLeft { get; set; }
        public string Title { get; set; } = string.Empty;
        public string? Excerpt { get; set; }
        public Guid? CoverImageFileId { get; set; }
        public string DraftHtml { get; set; } = string.Empty;
        public string? DraftCss { get; set; }
        public string? DraftJs { get; set; }
        public DateTime? DraftUpdatedAt { get; set; }
        public string? PublishedHtml { get; set; }
        public string? PublishedCss { get; set; }
        public string? PublishedJs { get; set; }
        public string? PublishedHash { get; set; }
        public DateTime? PublishedAt { get; set; }
        public bool IsPublished { get; set; }
        public bool HasUnpublishedChanges { get; set; }
        public string? MetaTitle { get; set; }
        public string? MetaDescription { get; set; }
        public Guid? OgImageFileId { get; set; }
        public string? CanonicalUrl { get; set; }
        public bool NoIndex { get; set; }
        public PageReviewStatus ReviewStatus { get; set; }
        public string? ReviewNote { get; set; }
        public string? SourceCulture { get; set; }
        public bool SourceChangedSinceTranslation { get; set; }
    }

    public class PageListItemDto : EntityDto<Guid>
    {
        public PageKind Kind { get; set; }
        public string Slug { get; set; } = string.Empty;
        public PageStatus Status { get; set; }
        public string Title { get; set; } = string.Empty;
        public List<string> Cultures { get; set; } = new List<string>();
        public PageReviewStatus ReviewStatus { get; set; }
        public bool HasUnpublishedChanges { get; set; }
        public DateTime? PublishedAt { get; set; }
        public DateTime? ScheduledAt { get; set; }
        public DateTime? ExpiresAt { get; set; }
        public bool IsSectionTemplate { get; set; }
        public bool ShowInNavigation { get; set; }
        public Guid? EditLockUserId { get; set; }
        public string? EditLockUserName { get; set; }
        public DateTime? EditLockExpiresAt { get; set; }
        public DateTime? LastModificationTime { get; set; }
    }

    public class GetPagesInput : PagedAndSortedResultRequestDto
    {
        public PageKind? Kind { get; set; }
        public PageStatus? Status { get; set; }
        public PageReviewStatus? ReviewStatus { get; set; }
        public bool? IsSectionTemplate { get; set; }
        public string? Filter { get; set; }
    }

    public class CreatePageDto
    {
        public PageKind Kind { get; set; } = PageKind.Page;

        [Required]
        [StringLength(CMSConsts.MaxSlugLength)]
        public string Slug { get; set; } = string.Empty;

        [StringLength(CMSConsts.MaxCultureLength)]
        public string? Culture { get; set; }

        [Required]
        [StringLength(CMSConsts.MaxTitleLength)]
        public string Title { get; set; } = string.Empty;

        public string? Html { get; set; }
        public string? Css { get; set; }
        public string? Js { get; set; }

        [StringLength(CMSConsts.MaxExcerptLength)]
        public string? Excerpt { get; set; }

        /// <summary>Who wrote this first draft. Editor creates stay <see cref="PageRevisionSource.Manual"/>.</summary>
        public PageRevisionSource Source { get; set; } = PageRevisionSource.Manual;

        public Guid? TemplateId { get; set; }

        /// <summary>Marks a new partial as a section template. Ignored for other kinds.</summary>
        public bool IsSectionTemplate { get; set; }

        /// <summary>Section-template partials whose HTML seeds the new page, in order.</summary>
        public List<Guid> SectionTemplateIds { get; set; } = new List<Guid>();
    }

    public class UpdatePageDto
    {
        [Required]
        [StringLength(CMSConsts.MaxSlugLength)]
        public string Slug { get; set; } = string.Empty;

        public Guid? TemplateId { get; set; }
        public Guid? AuthorUserId { get; set; }
        public bool ShowInNavigation { get; set; }
        public int NavigationOrder { get; set; }

        /// <summary>When false, the public breadcrumb stays in the page for search engines and is not shown.</summary>
        public bool ShowBreadcrumb { get; set; }
        public bool IsSectionTemplate { get; set; }
    }

    public class SavePageDraftDto
    {
        [Required]
        [StringLength(CMSConsts.MaxCultureLength)]
        public string Culture { get; set; } = string.Empty;

        [Required]
        [StringLength(CMSConsts.MaxTitleLength)]
        public string Title { get; set; } = string.Empty;

        [StringLength(CMSConsts.MaxExcerptLength)]
        public string? Excerpt { get; set; }

        public Guid? CoverImageFileId { get; set; }

        [StringLength(CMSConsts.MaxHtmlLength)]
        public string Html { get; set; } = string.Empty;

        [StringLength(CMSConsts.MaxCssLength)]
        public string? Css { get; set; }

        [StringLength(CMSConsts.MaxJsLength)]
        public string? Js { get; set; }

        public PageRevisionSource Source { get; set; } = PageRevisionSource.Manual;
    }

    public class SavePageDraftResultDto
    {
        public PageVariantDto Variant { get; set; } = new PageVariantDto();
        public List<CmsStyleGuardIssueDto> StyleWarnings { get; set; } = new List<CmsStyleGuardIssueDto>();
        public Guid? RevisionId { get; set; }
    }

    /// <summary>
    /// A page created and filled in the current unit of work. A later save in a new transaction
    /// cannot see an insert that has not been committed yet.
    /// </summary>
    public class CreatePageDraftResultDto
    {
        public PageDto Page { get; set; } = new PageDto();
        public SavePageDraftResultDto Draft { get; set; } = new SavePageDraftResultDto();
    }

    public class CmsStyleGuardIssueDto
    {
        public string Code { get; set; } = string.Empty;
        public string Detail { get; set; } = string.Empty;
        public bool IsBlocking { get; set; }
    }

    public class UpdatePageSeoDto
    {
        [Required]
        public string Culture { get; set; } = string.Empty;

        [StringLength(CMSConsts.MaxTitleLength)]
        public string? MetaTitle { get; set; }

        [StringLength(CMSConsts.MaxMetaDescriptionLength)]
        public string? MetaDescription { get; set; }

        public Guid? OgImageFileId { get; set; }

        [StringLength(CMSConsts.MaxUrlLength)]
        public string? CanonicalUrl { get; set; }

        public bool NoIndex { get; set; }
    }

    public class AddPageVariantDto
    {
        [Required]
        [StringLength(CMSConsts.MaxCultureLength)]
        public string Culture { get; set; } = string.Empty;

        [StringLength(CMSConsts.MaxTitleLength)]
        public string? Title { get; set; }

        /// <summary>Copies draft HTML/CSS/JS from this culture and records it as the translation source.</summary>
        public string? CopyFromCulture { get; set; }
    }

    public class PublishPageDto
    {
        /// <summary>Publishes one culture; null publishes every variant.</summary>
        public string? Culture { get; set; }
    }

    public class SchedulePageDto
    {
        public DateTime PublishAt { get; set; }
        public DateTime? ExpiresAt { get; set; }
    }

    public class DuplicatePageDto
    {
        [Required]
        [StringLength(CMSConsts.MaxSlugLength)]
        public string Slug { get; set; } = string.Empty;

        [StringLength(CMSConsts.MaxTitleLength)]
        public string? Title { get; set; }
    }

    public class ImportSectionTemplateDto
    {
        /// <summary>File contents. Length is checked by the import service so an oversized section returns a localized error.</summary>
        [Required]
        public string Html { get; set; } = string.Empty;

        [StringLength(CMSConsts.MaxTitleLength)]
        public string? FileName { get; set; }

        [StringLength(CMSConsts.MaxCultureLength)]
        public string? Culture { get; set; }

        [StringLength(CMSConsts.MaxTitleLength)]
        public string? Title { get; set; }

        [StringLength(CMSConsts.MaxSlugLength)]
        public string? Slug { get; set; }
    }

    public class SaveAsSectionTemplateDto
    {
        [Required]
        public string Culture { get; set; } = string.Empty;

        [Required]
        public string SectionId { get; set; } = string.Empty;

        [Required]
        [StringLength(CMSConsts.MaxSlugLength)]
        public string Slug { get; set; } = string.Empty;

        [Required]
        [StringLength(CMSConsts.MaxTitleLength)]
        public string Title { get; set; } = string.Empty;
    }

    public class PageEditLockDto
    {
        public bool Acquired { get; set; }
        public Guid? LockedByUserId { get; set; }
        public string? LockedByUserName { get; set; }
        public DateTime? ExpiresAt { get; set; }
    }

    public class SectionTemplateDto : EntityDto<Guid>
    {
        public string Slug { get; set; } = string.Empty;
        public string Title { get; set; } = string.Empty;
        public string Html { get; set; } = string.Empty;
    }

    public class PageSectionOutlineDto
    {
        public string SectionId { get; set; } = string.Empty;
        public string Tag { get; set; } = string.Empty;
        public string? Heading { get; set; }
        public string? CssClass { get; set; }
        public int Length { get; set; }
        public List<string> Blocks { get; set; } = new List<string>();
    }
}
