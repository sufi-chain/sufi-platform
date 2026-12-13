using Microsoft.AspNetCore.Mvc;
using SufiChain.SufiPlatform.AspNetCore.Mvc.Controllers;
using SufiChain.SufiPlatform.SufiCMS.Engagement;
using Volo.Abp;

namespace SufiChain.SufiPlatform.SufiCMS.Controllers;

[Area(CMSConsts.ModuleName)]
[RemoteService(Name = CMSConsts.ModuleName)]
[Route("api/cms/public/engagement")]
public class PublicEngagementController : SufiControllerBase, IPublicEngagementAppService
{
    private readonly IPublicEngagementAppService _service;

    public PublicEngagementController(IPublicEngagementAppService service)
    {
        _service = service;
    }

    [HttpGet("{pageId}")]
    public virtual Task<EngagementSummaryDto> GetSummaryAsync(Guid pageId)
        => _service.GetSummaryAsync(pageId);

    [HttpPost("comments")]
    public virtual Task<PublicCommentDto> AddCommentAsync(CreateCommentDto input)
        => _service.AddCommentAsync(input);

    [HttpPost("reactions")]
    public virtual Task<ReactionSummaryDto> ReactAsync(ReactToContentDto input)
        => _service.ReactAsync(input);

    [HttpPost("ratings")]
    public virtual Task<RatingSummaryDto> RateAsync(RateContentDto input)
        => _service.RateAsync(input);
}
