using SufiChain.SufiPlatform.Application.Dtos;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Volo.Abp.Application.Services;

namespace SufiChain.SufiPlatform.SufiCMS.PendingActions
{
    public class CmsPendingActionDto : EntityDto<Guid>
    {
        public CmsPendingActionKind Kind { get; set; }
        public Guid? PageId { get; set; }
        public string? Culture { get; set; }
        public string Summary { get; set; } = string.Empty;
        public string PayloadJson { get; set; } = "{}";
        public Guid RequestedByUserId { get; set; }
        public Guid? HooshvareSessionId { get; set; }
        public CmsPendingActionStatus Status { get; set; }
        public DateTime ExpiresAt { get; set; }
        public string? ResultJson { get; set; }
        public string? Error { get; set; }
        public DateTime CreationTime { get; set; }
        public DateTime? ResolvedAt { get; set; }
    }

    public class GetCmsPendingActionsInput
    {
        /// <summary>The chat session of the CMS conversation that proposed the action (sufi-chain#340).</summary>
        public Guid? HooshvareSessionId { get; set; }

        /// <summary>
        /// Only <see cref="CmsPendingActionStatus.Pending"/> returns proposals that can still be confirmed: expired ones are left out.
        /// </summary>
        public CmsPendingActionStatus? Status { get; set; }

        /// <summary>Only proposals for this page, so the editor can show them again after a reload (sufi-chain#340).</summary>
        public Guid? PageId { get; set; }
    }

    public class ConfirmCmsPendingActionDto
    {
        /// <summary>User-edited payload (for example an adjusted image prompt). Must keep the same shape.</summary>
        public string? EditedPayloadJson { get; set; }

        /// <summary>File uploaded through the card's uploader for <see cref="CmsPendingActionKind.Upload"/>.</summary>
        public Guid? UploadedFileId { get; set; }
    }

    /// <summary>
    /// Pending actions are created by Hooshvare proposal tools and can only be confirmed from the UI.
    /// </summary>
    public interface ICmsPendingActionAppService : IApplicationService
    {
        Task<List<CmsPendingActionDto>> GetListAsync(GetCmsPendingActionsInput input);
        Task<CmsPendingActionDto> GetAsync(Guid id);
        Task<CmsPendingActionDto> ConfirmAsync(Guid id, ConfirmCmsPendingActionDto input);
        Task<CmsPendingActionDto> RejectAsync(Guid id);

        /// <summary>Publish requests waiting for a reviewer with Pages.Publish. Host content stays on the host.</summary>
        Task<List<CmsPendingActionDto>> GetPublishQueueAsync(Guid? pageId);
    }

    public static class CmsPendingActionPayloads
    {
        public class Upload
        {
            public string FolderPath { get; set; } = CMSConsts.MediaUploadsFolder;
            public string? Purpose { get; set; }
            public string? TargetElementId { get; set; }
        }

        public class GenerateImage
        {
            public string Prompt { get; set; } = string.Empty;
            public string Size { get; set; } = "1024x1024";
            public string FolderPath { get; set; } = CMSConsts.MediaGeneratedFolder;
            public string? Alt { get; set; }
            public string? TargetElementId { get; set; }

            /// <summary>AI workspace of the requesting Hooshvare; must support image generation.</summary>
            public string WorkspaceName { get; set; } = string.Empty;
        }

        public class PromoteAttachment
        {
            public Guid AttachmentFileId { get; set; }
            public string FolderPath { get; set; } = CMSConsts.MediaUploadsFolder;
            public string? Alt { get; set; }
            public string? TargetElementId { get; set; }
        }

        public class StyleChange
        {
            /// <summary>
            /// The complete proposed stylesheet. When <see cref="AppliesToPage"/> is true this is the page
            /// stylesheet; otherwise it is the site stylesheet. Null leaves that stylesheet unchanged.
            /// </summary>
            public string? Css { get; set; }
            public string? DesignTokens { get; set; }
            public string? Reason { get; set; }

            /// <summary>True writes <see cref="Css"/> onto the pending action's page. False writes the site design system.</summary>
            public bool AppliesToPage { get; set; }
        }

        public class SiteDraft
        {
            public string? DesignTokens { get; set; }
            public string? DesignNotes { get; set; }
            public string? Css { get; set; }
            public List<SiteDraftPage> Pages { get; set; } = new List<SiteDraftPage>();
        }

        public class SiteDraftPage
        {
            public PageKind Kind { get; set; } = PageKind.Page;
            public string Slug { get; set; } = string.Empty;
            public string Title { get; set; } = string.Empty;
            public string Html { get; set; } = string.Empty;
            public string? Css { get; set; }
        }

        public class ImportSite
        {
            public string SourceUrl { get; set; } = string.Empty;
            public List<SiteDraftPage> Pages { get; set; } = new List<SiteDraftPage>();
            public List<string> ImageUrls { get; set; } = new List<string>();
        }

        public class Redirect
        {
            public string FromPath { get; set; } = string.Empty;
            public string ToPath { get; set; } = string.Empty;
            public RedirectType Type { get; set; } = RedirectType.Permanent;
        }

        /// <summary>Full proposed draft HTML for one page language. Saved only after the user confirms.</summary>
        public class SectionPatch
        {
            public string SectionId { get; set; } = string.Empty;
            public string Html { get; set; } = string.Empty;
        }

        /// <summary>A request to publish. Confirm is the only path that publishes.</summary>
        public class PublishPage
        {
            public Guid PageId { get; set; }
            public string? Culture { get; set; }
        }
    }
}
