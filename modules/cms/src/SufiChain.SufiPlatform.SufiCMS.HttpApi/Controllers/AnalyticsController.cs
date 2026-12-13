using Microsoft.AspNetCore.Mvc;
using SufiChain.SufiPlatform.AspNetCore.Mvc.Controllers;
using SufiChain.SufiPlatform.SufiCMS.Analytics;
using Volo.Abp;

namespace SufiChain.SufiPlatform.SufiCMS.Controllers;

[Area(CMSConsts.ModuleName)]
[RemoteService(Name = CMSConsts.ModuleName)]
[Route("api/cms/analytics")]
public class AnalyticsController : SufiControllerBase, IAnalyticsAppService
{
    private readonly IAnalyticsAppService _service;

    public AnalyticsController(IAnalyticsAppService service)
    {
        _service = service;
    }

    [HttpGet("dashboard")]
    public virtual Task<AnalyticsDashboardDto> GetDashboardAsync([FromQuery] GetAnalyticsDashboardInput input)
        => _service.GetDashboardAsync(input);
}
