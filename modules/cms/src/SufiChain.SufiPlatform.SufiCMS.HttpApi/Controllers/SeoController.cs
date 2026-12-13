using Microsoft.AspNetCore.Mvc;
using SufiChain.SufiPlatform.AspNetCore.Mvc.Controllers;
using SufiChain.SufiPlatform.SufiCMS.Seo;
using Volo.Abp;

namespace SufiChain.SufiPlatform.SufiCMS.Controllers;

[Area(CMSConsts.ModuleName)]
[RemoteService(Name = CMSConsts.ModuleName)]
[Route("api/cms/seo")]
public class SeoController : SufiControllerBase, ISeoAppService
{
    private readonly ISeoAppService _service;
    public SeoController(ISeoAppService service) => _service = service;

    [HttpGet("pages")] public virtual Task<List<PageSeoOverviewDto>> GetPageSeoOverviewAsync() => _service.GetPageSeoOverviewAsync();

    [HttpGet("redirects")] public virtual Task<List<RedirectRuleDto>> GetRedirectsAsync() => _service.GetRedirectsAsync();
    [HttpPost("redirects")] public virtual Task<RedirectRuleDto> CreateRedirectAsync(CreateRedirectRuleDto input) => _service.CreateRedirectAsync(input);
    [HttpPut("redirects/{id}")] public virtual Task<RedirectRuleDto> UpdateRedirectAsync(Guid id, UpdateRedirectRuleDto input) => _service.UpdateRedirectAsync(id, input);
    [HttpDelete("redirects/{id}")] public virtual Task DeleteRedirectAsync(Guid id) => _service.DeleteRedirectAsync(id);

    [HttpGet("robots")] public virtual Task<RobotsTxtDto> GetRobotsAsync() => _service.GetRobotsAsync();
    [HttpPut("robots")] public virtual Task<RobotsTxtDto> UpdateRobotsAsync(UpdateRobotsTxtDto input) => _service.UpdateRobotsAsync(input);
}
