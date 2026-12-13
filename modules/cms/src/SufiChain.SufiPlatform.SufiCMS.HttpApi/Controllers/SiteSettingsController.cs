using Microsoft.AspNetCore.Mvc;
using SufiChain.SufiPlatform.AspNetCore.Mvc.Controllers;
using SufiChain.SufiPlatform.SufiCMS.Delivery;
using SufiChain.SufiPlatform.SufiCMS.Media;
using SufiChain.SufiPlatform.SufiCMS.PendingActions;
using SufiChain.SufiPlatform.SufiCMS.Site;
using SufiChain.SufiPlatform.SufiCMS.Transfer;
using SufiChain.SufiPlatform.SufiCMS.Webhooks;
using Volo.Abp;
using Volo.Abp.Content;

namespace SufiChain.SufiPlatform.SufiCMS.Controllers;

[Area(CMSConsts.ModuleName)]
[RemoteService(Name = CMSConsts.ModuleName)]
[Route("api/cms/site")]
public class SiteSettingsController : SufiControllerBase, ISiteSettingsAppService
{
    private readonly ISiteSettingsAppService _service;
    public SiteSettingsController(ISiteSettingsAppService service) => _service = service;

    [HttpGet] public virtual Task<SiteSettingsDto> GetAsync() => _service.GetAsync();
    [HttpGet("available-cultures")] public virtual Task<List<CmsCultureDto>> GetAvailableCulturesAsync() => _service.GetAvailableCulturesAsync();
    [HttpPut("assets")] public virtual Task<SiteSettingsDto> UpdateAssetsAsync(UpdateSiteAssetsDto input) => _service.UpdateAssetsAsync(input);
    [HttpPost("assets/publish")] public virtual Task<SiteSettingsDto> PublishAssetsAsync() => _service.PublishAssetsAsync();
    [HttpPost("assets/discard")] public virtual Task<SiteSettingsDto> DiscardAssetsDraftAsync() => _service.DiscardAssetsDraftAsync();
    [HttpPut("design-system")] public virtual Task<SiteSettingsDto> UpdateDesignSystemAsync(UpdateDesignSystemDto input) => _service.UpdateDesignSystemAsync(input);
    [HttpPut("layout")] public virtual Task<SiteSettingsDto> UpdateLayoutAsync(UpdateSiteLayoutDto input) => _service.UpdateLayoutAsync(input);
    [HttpPut("cultures")] public virtual Task<SiteSettingsDto> UpdateCulturesAsync(UpdateSiteCulturesDto input) => _service.UpdateCulturesAsync(input);
    [HttpPut("general")] public virtual Task<SiteSettingsDto> UpdateGeneralAsync(UpdateSiteGeneralDto input) => _service.UpdateGeneralAsync(input);
    [HttpGet("ai-usage")] public virtual Task<CmsAiUsageDto> GetAiUsageAsync() => _service.GetAiUsageAsync();
    [HttpPost("onboarding/complete")] public virtual Task CompleteOnboardingAsync() => _service.CompleteOnboardingAsync();
}

[Area(CMSConsts.ModuleName)]
[RemoteService(Name = CMSConsts.ModuleName)]
[Route("api/cms/preview")]
public class CmsPreviewController : SufiControllerBase, ICmsPreviewAppService
{
    private readonly ICmsPreviewAppService _service;
    public CmsPreviewController(ICmsPreviewAppService service) => _service = service;

    [HttpGet("pages/{pageId}")] public virtual Task<CmsPublishedPageDto> GetDraftAsync(Guid pageId, [FromQuery] string? culture) => _service.GetDraftAsync(pageId, culture);
    [HttpGet("pages/by-slug")] public virtual Task<CmsPublishedPageDto?> GetDraftBySlugAsync([FromQuery] GetPublishedPageInput input) => _service.GetDraftBySlugAsync(input);
    [HttpGet("site")] public virtual Task<CmsSiteDto> GetDraftSiteAsync() => _service.GetDraftSiteAsync();
    [HttpGet("site/css")] public virtual Task<string?> GetDraftSiteCssAsync() => _service.GetDraftSiteCssAsync();
    [HttpGet("site/js")] public virtual Task<string?> GetDraftSiteJsAsync() => _service.GetDraftSiteJsAsync();
}

[Area(CMSConsts.ModuleName)]
[RemoteService(Name = CMSConsts.ModuleName)]
[Route("api/cms/media")]
public class CmsMediaController : SufiControllerBase, ICmsMediaAppService
{
    private readonly ICmsMediaAppService _service;
    public CmsMediaController(ICmsMediaAppService service) => _service = service;

    [HttpGet] public virtual Task<List<CmsMediaItemDto>> SearchAsync([FromQuery] SearchCmsMediaInput input) => _service.SearchAsync(input);
    [HttpGet("{fileId}")] public virtual Task<CmsMediaItemDto> GetAsync(Guid fileId) => _service.GetAsync(fileId);
    [HttpGet("{fileId}/usage")] public virtual Task<List<CmsMediaUsageDto>> GetUsageAsync(Guid fileId) => _service.GetUsageAsync(fileId);
    [HttpPost("usage-counts")] public virtual Task<Dictionary<Guid, int>> GetUsageCountsAsync(List<Guid> fileIds) => _service.GetUsageCountsAsync(fileIds);
}

[Area(CMSConsts.ModuleName)]
[RemoteService(Name = CMSConsts.ModuleName)]
[Route("api/cms/webhooks")]
public class CmsWebhookController : SufiControllerBase, ICmsWebhookAppService
{
    private readonly ICmsWebhookAppService _service;
    public CmsWebhookController(ICmsWebhookAppService service) => _service = service;

    [HttpGet] public virtual Task<List<CmsWebhookSubscriptionDto>> GetListAsync() => _service.GetListAsync();
    [HttpPost] public virtual Task<CmsWebhookSecretDto> CreateAsync(CreateUpdateCmsWebhookDto input) => _service.CreateAsync(input);
    [HttpPut("{id}")] public virtual Task<CmsWebhookSubscriptionDto> UpdateAsync(Guid id, CreateUpdateCmsWebhookDto input) => _service.UpdateAsync(id, input);
    [HttpDelete("{id}")] public virtual Task DeleteAsync(Guid id) => _service.DeleteAsync(id);
    [HttpPost("{id}/rotate-secret")] public virtual Task<CmsWebhookSecretDto> RotateSecretAsync(Guid id) => _service.RotateSecretAsync(id);
    [HttpGet("{id}/deliveries")] public virtual Task<List<CmsWebhookDeliveryDto>> GetDeliveriesAsync(Guid id) => _service.GetDeliveriesAsync(id);
    [HttpPost("{id}/test")] public virtual Task SendTestAsync(Guid id) => _service.SendTestAsync(id);
}

[Area(CMSConsts.ModuleName)]
[RemoteService(Name = CMSConsts.ModuleName)]
[Route("api/cms/pending-actions")]
public class CmsPendingActionController : SufiControllerBase, ICmsPendingActionAppService
{
    private readonly ICmsPendingActionAppService _service;
    public CmsPendingActionController(ICmsPendingActionAppService service) => _service = service;

    [HttpGet] public virtual Task<List<CmsPendingActionDto>> GetListAsync([FromQuery] GetCmsPendingActionsInput input) => _service.GetListAsync(input);
    [HttpGet("{id}")] public virtual Task<CmsPendingActionDto> GetAsync(Guid id) => _service.GetAsync(id);
    [HttpPost("{id}/confirm")] public virtual Task<CmsPendingActionDto> ConfirmAsync(Guid id, ConfirmCmsPendingActionDto input) => _service.ConfirmAsync(id, input);
    [HttpPost("{id}/reject")] public virtual Task<CmsPendingActionDto> RejectAsync(Guid id) => _service.RejectAsync(id);
    [HttpGet("publish-queue")] public virtual Task<List<CmsPendingActionDto>> GetPublishQueueAsync([FromQuery] Guid? pageId) => _service.GetPublishQueueAsync(pageId);
}

[Area(CMSConsts.ModuleName)]
[RemoteService(Name = CMSConsts.ModuleName)]
[Route("api/cms/transfer")]
public class CmsSiteTransferController : SufiControllerBase, ICmsSiteTransferAppService
{
    private readonly ICmsSiteTransferAppService _service;
    public CmsSiteTransferController(ICmsSiteTransferAppService service) => _service = service;

    [HttpGet("export")] public virtual Task<IRemoteStreamContent> ExportAsync() => _service.ExportAsync();

    [HttpPost("import")]
    [RequestSizeLimit(200L * 1024 * 1024)]
    public virtual Task<CmsSiteImportResultDto> ImportAsync(IRemoteStreamContent package) => _service.ImportAsync(package);

    [HttpGet("starters")] public virtual Task<List<CmsStarterSiteDto>> GetStarterSitesAsync() => _service.GetStarterSitesAsync();
    [HttpPost("starters/{key}")] public virtual Task<CmsSiteImportResultDto> InstallStarterSiteAsync(string key) => _service.InstallStarterSiteAsync(key);
}
