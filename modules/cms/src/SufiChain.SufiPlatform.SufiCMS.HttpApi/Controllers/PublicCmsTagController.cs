using Microsoft.AspNetCore.Mvc;
using SufiChain.SufiPlatform.AspNetCore.Mvc.Controllers;
using SufiChain.SufiPlatform.SufiCMS.Pages;
using Volo.Abp;

namespace SufiChain.SufiPlatform.SufiCMS.Controllers;

[Area(CMSConsts.ModuleName)]
[RemoteService(Name = CMSConsts.ModuleName)]
[Route("api/cms/public/tags")]
public class PublicCmsTagController : SufiControllerBase, IPublicCmsTagAppService
{
    private readonly IPublicCmsTagAppService _service;

    public PublicCmsTagController(IPublicCmsTagAppService service) => _service = service;

    [HttpGet("scope/{scope}")]
    public virtual Task<List<PublicCmsTagDto>> GetListByScopeAsync(string scope)
        => _service.GetListByScopeAsync(scope);
}
