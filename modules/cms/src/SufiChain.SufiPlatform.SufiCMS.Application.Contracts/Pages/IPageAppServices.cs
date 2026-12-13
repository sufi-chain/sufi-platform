using SufiChain.SufiPlatform.Application.Dtos;
using SufiChain.SufiPlatform.SufiCMS.Site;
using SufiChain.SufiPlatform.Tags.Tags;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Volo.Abp.Application.Services;

namespace SufiChain.SufiPlatform.SufiCMS.Pages
{
    public class CmsPageListDefaultsDto
    {
        public string DefaultCulture { get; set; } = "en";
        public bool OnboardingCompleted { get; set; }
        public List<CmsCultureDto> EnabledCultures { get; set; } = new();
    }

    public interface IPageAppService : IApplicationService
    {
        Task<PagedResultDto<PageListItemDto>> GetListAsync(GetPagesInput input);

        /// <summary>Culture and onboarding fields the content list needs. Requires Pages, not Site Settings.</summary>
        Task<CmsPageListDefaultsDto> GetListDefaultsAsync();
        Task<PageDto> GetAsync(Guid id);
        Task<PageDto> CreateAsync(CreatePageDto input);

        /// <summary>
        /// Creates the page and stores the first draft in the current unit of work.
        /// </summary>
        Task<CreatePageDraftResultDto> CreateWithDraftAsync(CreatePageDto input);
        Task<PageDto> UpdateAsync(Guid id, UpdatePageDto input);
        Task DeleteAsync(Guid id);

        Task<SavePageDraftResultDto> SaveDraftAsync(Guid id, SavePageDraftDto input);
        Task<PageVariantDto> UpdateSeoAsync(Guid id, UpdatePageSeoDto input);
        Task<PageDto> AddVariantAsync(Guid id, AddPageVariantDto input);
        Task<PageDto> RemoveVariantAsync(Guid id, string culture);

        Task<PageDto> PublishAsync(Guid id, PublishPageDto input);
        Task<PageDto> UnpublishAsync(Guid id);
        Task<PageDto> ScheduleAsync(Guid id, SchedulePageDto input);
        Task<PageDto> ClearScheduleAsync(Guid id);

        Task<PageDto> DuplicateAsync(Guid id, DuplicatePageDto input);
        Task<PageDto> SaveAsSectionTemplateAsync(Guid id, SaveAsSectionTemplateDto input);

        /// <summary>Saves one HTML file as a draft section template. Does not call a model and does not publish.</summary>
        Task<PageDto> ImportSectionTemplateAsync(ImportSectionTemplateDto input);
        Task<List<SectionTemplateDto>> GetSectionTemplatesAsync();
        Task<List<PageSectionOutlineDto>> GetOutlineAsync(Guid id, string culture);

        /// <summary>Acquires or renews the edit lock (heartbeat). <paramref name="takeOver"/> replaces another user's lock.</summary>
        Task<PageEditLockDto> AcquireLockAsync(Guid id, bool takeOver = false);
        Task ReleaseLockAsync(Guid id);
    }

    public interface IPageRevisionAppService : IApplicationService
    {
        Task<List<PageRevisionDto>> GetListAsync(GetPageRevisionsInput input);
        Task<PageRevisionDetailDto> GetAsync(Guid id);

        /// <summary>Copies the revision into the current draft (a new revision records the restore).</summary>
        Task RestoreAsync(Guid id);
    }

    public interface ICmsInlineEditAppService : IApplicationService
    {
        Task<InlineEditResultDto> PatchElementAsync(PatchElementDto input);
        Task<InlineEditResultDto> PatchImageAsync(PatchImageDto input);
        Task<InlineEditResultDto> SectionActionAsync(SectionActionDto input);
        Task<InlineEditResultDto> PatchSectionAsync(PatchSectionDto input);
    }

    public interface ICmsReviewAppService : IApplicationService
    {
        Task<List<PageReviewItemDto>> GetQueueAsync();
        Task RequestReviewAsync(PageReviewActionDto input);
        Task ApproveAsync(PageReviewActionDto input);
        Task RequestChangesAsync(PageReviewActionDto input);
    }

    public interface ICmsPreviewShareAppService : IApplicationService
    {
        Task<PreviewShareLinkDto> CreateAsync(CreatePreviewShareDto input);
        Task RevokeAllAsync(Guid pageId);
    }

    public interface ICmsPageTagAppService : IApplicationService
    {
        Task<List<TagDto>> GetTagsAsync(Guid pageId);
        Task<List<TagDto>> SearchAsync(SearchCmsPageTagsInput input);
        Task<TagDto> CreateTagAsync(CreateCmsPageTagDto input);
        Task SyncTagsAsync(Guid pageId, SyncCmsPageTagsInput input);
    }

    public class SearchCmsPageTagsInput
    {
        public string Scope { get; set; } = CMSConsts.TagScope;
        public string? Filter { get; set; }
        public int MaxResultCount { get; set; } = 20;
    }

    public class CreateCmsPageTagDto
    {
        public string Scope { get; set; } = CMSConsts.TagScope;
        public string Name { get; set; } = string.Empty;
    }

    public class SyncCmsPageTagsInput
    {
        public string Scope { get; set; } = CMSConsts.TagScope;
        public List<Guid> TagIds { get; set; } = new List<Guid>();
    }
}
