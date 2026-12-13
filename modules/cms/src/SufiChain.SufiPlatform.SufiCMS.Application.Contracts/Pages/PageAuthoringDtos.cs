using SufiChain.SufiPlatform.Application.Dtos;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace SufiChain.SufiPlatform.SufiCMS.Pages
{
    public class PageRevisionDto : EntityDto<Guid>
    {
        public Guid? PageId { get; set; }
        public string Culture { get; set; } = string.Empty;
        public PageRevisionSource Source { get; set; }
        public DateTime CreationTime { get; set; }
        public DateTime LastSavedAt { get; set; }
        public Guid? CreatorId { get; set; }
        public string? CreatorName { get; set; }
        public int HtmlLength { get; set; }
    }

    public class PageRevisionDetailDto : PageRevisionDto
    {
        public string Html { get; set; } = string.Empty;
        public string? Css { get; set; }
        public string? Js { get; set; }
    }

    public class GetPageRevisionsInput
    {
        /// <summary>Null lists site-level (global CSS/JS) revisions.</summary>
        public Guid? PageId { get; set; }

        [Required]
        public string Culture { get; set; } = string.Empty;

        public int MaxResultCount { get; set; } = CMSConsts.MaxRevisionsPerVariant;
    }

    public class PatchElementDto
    {
        public Guid PageId { get; set; }

        [Required]
        public string Culture { get; set; } = string.Empty;

        [Required]
        public string ElementId { get; set; } = string.Empty;

        [StringLength(CMSConsts.MaxExcerptLength * 8)]
        public string InnerHtml { get; set; } = string.Empty;
    }

    public class PatchImageDto
    {
        public Guid PageId { get; set; }

        [Required]
        public string Culture { get; set; } = string.Empty;

        [Required]
        public string ElementId { get; set; } = string.Empty;

        /// <summary>A <c>cms-media</c> file; the element src becomes <c>/cms/media/{id}/{name}</c>.</summary>
        public Guid? FileId { get; set; }

        [StringLength(CMSConsts.MaxDescriptionLength)]
        public string? Alt { get; set; }
    }

    public class SectionActionDto
    {
        public Guid PageId { get; set; }

        [Required]
        public string Culture { get; set; } = string.Empty;

        [Required]
        public string SectionId { get; set; } = string.Empty;

        public CmsSectionActionType Action { get; set; }

        /// <summary>Section-template partial used by <see cref="CmsSectionActionType.InsertFromTemplate"/>.</summary>
        public Guid? TemplatePageId { get; set; }
    }

    public class PatchSectionDto
    {
        public Guid PageId { get; set; }

        [Required]
        public string Culture { get; set; } = string.Empty;

        /// <summary>Section to replace; null appends a new section after <see cref="AfterSectionId"/>.</summary>
        public string? SectionId { get; set; }

        public string? AfterSectionId { get; set; }

        [Required]
        [StringLength(CMSConsts.MaxHtmlLength)]
        public string Html { get; set; } = string.Empty;

        public PageRevisionSource Source { get; set; } = PageRevisionSource.Hooshvare;
    }

    public class InlineEditResultDto
    {
        public string Html { get; set; } = string.Empty;
        public DateTime? DraftUpdatedAt { get; set; }
        public List<CmsStyleGuardIssueDto> StyleWarnings { get; set; } = new List<CmsStyleGuardIssueDto>();
    }

    public class PageReviewActionDto
    {
        public Guid PageId { get; set; }

        [Required]
        public string Culture { get; set; } = string.Empty;

        [StringLength(CMSConsts.MaxReviewNoteLength)]
        public string? Note { get; set; }
    }

    public class PageReviewItemDto
    {
        public Guid PageId { get; set; }
        public PageKind Kind { get; set; }
        public string Slug { get; set; } = string.Empty;
        public string Culture { get; set; } = string.Empty;
        public string Title { get; set; } = string.Empty;
        public PageReviewStatus ReviewStatus { get; set; }
        public string? ReviewNote { get; set; }
        public DateTime? DraftUpdatedAt { get; set; }
    }

    public class CreatePreviewShareDto
    {
        public Guid PageId { get; set; }

        [Required]
        public string Culture { get; set; } = string.Empty;
    }

    public class PreviewShareLinkDto
    {
        public string Token { get; set; } = string.Empty;
        public string Url { get; set; } = string.Empty;
        public DateTime ExpiresAt { get; set; }
    }
}
