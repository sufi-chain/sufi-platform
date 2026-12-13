using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using SufiChain.SufiPlatform.AspNetCore.Mvc.Controllers;
using SufiChain.SufiPlatform.SufiCMS.Analytics;
using Volo.Abp;

namespace SufiChain.SufiPlatform.SufiCMS.Controllers;

/// <summary>
/// Anonymous page-view capture. Recording a view is not a CSRF-sensitive action, so the
/// action does not require an antiforgery token. Public browsers often already hold
/// <c>XSRF-TOKEN</c> or the Identity cookie, and ABP would otherwise reject the POST with 400.
/// </summary>
[Area(CMSConsts.ModuleName)]
[RemoteService(Name = CMSConsts.ModuleName)]
[Route("api/cms/public/analytics")]
[AllowAnonymous]
[IgnoreAntiforgeryToken]
public class PublicAnalyticsController : SufiControllerBase, IPublicAnalyticsAppService
{
    private readonly IPublicAnalyticsAppService _service;

    public PublicAnalyticsController(IPublicAnalyticsAppService service)
    {
        _service = service;
    }

    [HttpPost("capture")]
    [RequestSizeLimit(CMSConsts.MaxAnalyticsCaptureBodyBytes)]
    [AnalyticsCaptureSizeLimit]
    public virtual Task CaptureAsync([FromBody] CaptureAnalyticsEventDto input)
        => _service.CaptureAsync(input);
}

/// <summary>
/// Rejects a declared body over the capture limit with 413 before the body is read, so the
/// request-size exception is not logged as an internal error.
/// </summary>
[AttributeUsage(AttributeTargets.Method)]
public sealed class AnalyticsCaptureSizeLimitAttribute : Attribute, IResourceFilter
{
    public void OnResourceExecuting(ResourceExecutingContext context)
    {
        var length = context.HttpContext.Request.ContentLength;
        if (length > CMSConsts.MaxAnalyticsCaptureBodyBytes)
        {
            context.Result = new StatusCodeResult(StatusCodes.Status413PayloadTooLarge);
        }
    }

    public void OnResourceExecuted(ResourceExecutedContext context)
    {
    }
}
