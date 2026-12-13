using Microsoft.AspNetCore.Mvc;
using SufiChain.SufiPlatform.Application.Dtos;
using SufiChain.SufiPlatform.AspNetCore.Mvc.Controllers;
using SufiChain.SufiPlatform.SufiCMS.Pages;
using Volo.Abp;

namespace SufiChain.SufiPlatform.SufiCMS.Controllers;

[Area(CMSConsts.ModuleName)]
[RemoteService(Name = CMSConsts.ModuleName)]
[Route("api/cms/pages")]
public class PageController : SufiControllerBase, IPageAppService
{
    private readonly IPageAppService _service;
    public PageController(IPageAppService service) => _service = service;

    [HttpGet] public virtual Task<PagedResultDto<PageListItemDto>> GetListAsync([FromQuery] GetPagesInput input) => _service.GetListAsync(input);
    [HttpGet("list-defaults")] public virtual Task<CmsPageListDefaultsDto> GetListDefaultsAsync() => _service.GetListDefaultsAsync();
    [HttpGet("{id}")] public virtual Task<PageDto> GetAsync(Guid id) => _service.GetAsync(id);
    [HttpPost] public virtual Task<PageDto> CreateAsync(CreatePageDto input) => _service.CreateAsync(input);
    [NonAction] public virtual Task<CreatePageDraftResultDto> CreateWithDraftAsync(CreatePageDto input) => _service.CreateWithDraftAsync(input);
    [HttpPut("{id}")] public virtual Task<PageDto> UpdateAsync(Guid id, UpdatePageDto input) => _service.UpdateAsync(id, input);
    [HttpDelete("{id}")] public virtual Task DeleteAsync(Guid id) => _service.DeleteAsync(id);

    [HttpPut("{id}/draft")] public virtual Task<SavePageDraftResultDto> SaveDraftAsync(Guid id, SavePageDraftDto input) => _service.SaveDraftAsync(id, input);
    [HttpPut("{id}/seo")] public virtual Task<PageVariantDto> UpdateSeoAsync(Guid id, UpdatePageSeoDto input) => _service.UpdateSeoAsync(id, input);
    [HttpPost("{id}/variants")] public virtual Task<PageDto> AddVariantAsync(Guid id, AddPageVariantDto input) => _service.AddVariantAsync(id, input);
    [HttpDelete("{id}/variants/{culture}")] public virtual Task<PageDto> RemoveVariantAsync(Guid id, string culture) => _service.RemoveVariantAsync(id, culture);

    [HttpPost("{id}/publish")] public virtual Task<PageDto> PublishAsync(Guid id, PublishPageDto input) => _service.PublishAsync(id, input);
    [HttpPost("{id}/unpublish")] public virtual Task<PageDto> UnpublishAsync(Guid id) => _service.UnpublishAsync(id);
    [HttpPost("{id}/schedule")] public virtual Task<PageDto> ScheduleAsync(Guid id, SchedulePageDto input) => _service.ScheduleAsync(id, input);
    [HttpDelete("{id}/schedule")] public virtual Task<PageDto> ClearScheduleAsync(Guid id) => _service.ClearScheduleAsync(id);

    [HttpPost("{id}/duplicate")] public virtual Task<PageDto> DuplicateAsync(Guid id, DuplicatePageDto input) => _service.DuplicateAsync(id, input);
    [HttpPost("{id}/section-template")] public virtual Task<PageDto> SaveAsSectionTemplateAsync(Guid id, SaveAsSectionTemplateDto input) => _service.SaveAsSectionTemplateAsync(id, input);
    [HttpPost("section-templates/import")]
    [RequestSizeLimit(4 * 1024 * 1024)]
    public virtual Task<PageDto> ImportSectionTemplateAsync(ImportSectionTemplateDto input) => _service.ImportSectionTemplateAsync(input);
    [HttpGet("section-templates")] public virtual Task<List<SectionTemplateDto>> GetSectionTemplatesAsync() => _service.GetSectionTemplatesAsync();
    [HttpGet("{id}/outline")] public virtual Task<List<PageSectionOutlineDto>> GetOutlineAsync(Guid id, [FromQuery] string culture) => _service.GetOutlineAsync(id, culture);

    [HttpPost("{id}/lock")] public virtual Task<PageEditLockDto> AcquireLockAsync(Guid id, [FromQuery] bool takeOver = false) => _service.AcquireLockAsync(id, takeOver);
    [HttpDelete("{id}/lock")] public virtual Task ReleaseLockAsync(Guid id) => _service.ReleaseLockAsync(id);
}

[Area(CMSConsts.ModuleName)]
[RemoteService(Name = CMSConsts.ModuleName)]
[Route("api/cms/revisions")]
public class PageRevisionController : SufiControllerBase, IPageRevisionAppService
{
    private readonly IPageRevisionAppService _service;
    public PageRevisionController(IPageRevisionAppService service) => _service = service;

    [HttpGet] public virtual Task<List<PageRevisionDto>> GetListAsync([FromQuery] GetPageRevisionsInput input) => _service.GetListAsync(input);
    [HttpGet("{id}")] public virtual Task<PageRevisionDetailDto> GetAsync(Guid id) => _service.GetAsync(id);
    [HttpPost("{id}/restore")] public virtual Task RestoreAsync(Guid id) => _service.RestoreAsync(id);
}

[Area(CMSConsts.ModuleName)]
[RemoteService(Name = CMSConsts.ModuleName)]
[Route("api/cms/inline-edit")]
public class CmsInlineEditController : SufiControllerBase, ICmsInlineEditAppService
{
    private readonly ICmsInlineEditAppService _service;
    public CmsInlineEditController(ICmsInlineEditAppService service) => _service = service;

    [HttpPost("element")] public virtual Task<InlineEditResultDto> PatchElementAsync(PatchElementDto input) => _service.PatchElementAsync(input);
    [HttpPost("image")] public virtual Task<InlineEditResultDto> PatchImageAsync(PatchImageDto input) => _service.PatchImageAsync(input);
    [HttpPost("section-action")] public virtual Task<InlineEditResultDto> SectionActionAsync(SectionActionDto input) => _service.SectionActionAsync(input);
    [HttpPost("section")] public virtual Task<InlineEditResultDto> PatchSectionAsync(PatchSectionDto input) => _service.PatchSectionAsync(input);
}

[Area(CMSConsts.ModuleName)]
[RemoteService(Name = CMSConsts.ModuleName)]
[Route("api/cms/review")]
public class CmsReviewController : SufiControllerBase, ICmsReviewAppService
{
    private readonly ICmsReviewAppService _service;
    public CmsReviewController(ICmsReviewAppService service) => _service = service;

    [HttpGet("queue")] public virtual Task<List<PageReviewItemDto>> GetQueueAsync() => _service.GetQueueAsync();
    [HttpPost("request")] public virtual Task RequestReviewAsync(PageReviewActionDto input) => _service.RequestReviewAsync(input);
    [HttpPost("approve")] public virtual Task ApproveAsync(PageReviewActionDto input) => _service.ApproveAsync(input);
    [HttpPost("request-changes")] public virtual Task RequestChangesAsync(PageReviewActionDto input) => _service.RequestChangesAsync(input);
}

[Area(CMSConsts.ModuleName)]
[RemoteService(Name = CMSConsts.ModuleName)]
[Route("api/cms/preview-shares")]
public class CmsPreviewShareController : SufiControllerBase, ICmsPreviewShareAppService
{
    private readonly ICmsPreviewShareAppService _service;
    public CmsPreviewShareController(ICmsPreviewShareAppService service) => _service = service;

    [HttpPost] public virtual Task<PreviewShareLinkDto> CreateAsync(CreatePreviewShareDto input) => _service.CreateAsync(input);
    [HttpDelete("{pageId}")] public virtual Task RevokeAllAsync(Guid pageId) => _service.RevokeAllAsync(pageId);
}

[Area(CMSConsts.ModuleName)]
[RemoteService(Name = CMSConsts.ModuleName)]
[Route("api/cms/page-tags")]
public class CmsPageTagController : SufiControllerBase, ICmsPageTagAppService
{
    private readonly ICmsPageTagAppService _service;
    public CmsPageTagController(ICmsPageTagAppService service) => _service = service;

    [HttpGet("{pageId}")] public virtual Task<List<SufiChain.SufiPlatform.Tags.Tags.TagDto>> GetTagsAsync(Guid pageId) => _service.GetTagsAsync(pageId);
    [HttpGet("search")] public virtual Task<List<SufiChain.SufiPlatform.Tags.Tags.TagDto>> SearchAsync([FromQuery] SearchCmsPageTagsInput input) => _service.SearchAsync(input);
    [HttpPost] public virtual Task<SufiChain.SufiPlatform.Tags.Tags.TagDto> CreateTagAsync(CreateCmsPageTagDto input) => _service.CreateTagAsync(input);
    [HttpPut("{pageId}")] public virtual Task SyncTagsAsync(Guid pageId, SyncCmsPageTagsInput input) => _service.SyncTagsAsync(pageId, input);
}
