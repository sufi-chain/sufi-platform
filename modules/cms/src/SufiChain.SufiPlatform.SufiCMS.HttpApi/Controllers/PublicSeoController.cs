using Microsoft.AspNetCore.Mvc;
using SufiChain.SufiPlatform.AspNetCore.Mvc.Controllers;
using SufiChain.SufiPlatform.SufiCMS.Seo;
using Volo.Abp;

namespace SufiChain.SufiPlatform.SufiCMS.Controllers;

[Area(CMSConsts.ModuleName)]
[RemoteService(Name = CMSConsts.ModuleName)]
[Route("api/cms/public/seo")]
public class PublicSeoController : SufiControllerBase, IPublicSeoAppService
{
    private readonly IPublicSeoAppService _service;
    public PublicSeoController(IPublicSeoAppService service) => _service = service;

    [HttpGet("robots")] public virtual Task<RobotsTxtDto> GetRobotsAsync() => _service.GetRobotsAsync();
    [HttpGet("redirect")] public virtual Task<PublicRedirectRuleDto?> FindRedirectAsync([FromQuery] string fromPath) => _service.FindRedirectAsync(fromPath);
    [HttpGet("sitemap")] public virtual Task<List<SitemapUrlDto>> GetSitemapAsync() => _service.GetSitemapAsync();
    [HttpGet("sitemap-delivery")] public virtual Task<List<SitemapUrlDto>> GetDeliverySitemapAsync() => _service.GetDeliverySitemapAsync();
}
