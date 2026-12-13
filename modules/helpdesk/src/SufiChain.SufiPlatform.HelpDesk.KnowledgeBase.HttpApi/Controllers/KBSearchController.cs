using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.Search;
using SufiChain.SufiPlatform.Application.Dtos;
using SufiChain.SufiPlatform.AspNetCore.Mvc.Controllers;
using Volo.Abp;

namespace SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.Controllers;

[Area(KnowledgeBaseConsts.ModuleName)]
[RemoteService(Name = KnowledgeBaseConsts.ModuleName)]
[Route("api/helpdesk/kb/search")]
public class KBSearchController : SufiControllerBase, IKBSearchAppService
{
    private readonly IKBSearchAppService _searchAppService;

    public KBSearchController(IKBSearchAppService searchAppService)
    {
        _searchAppService = searchAppService;
    }

    [HttpGet]
    [EnableRateLimiting(KnowledgeBasePublicRateLimitPolicies.Search)]
    public virtual Task<PagedResultDto<KBSearchResultDto>> SearchAsync(KBSearchInput input)
    {
        return _searchAppService.SearchAsync(input);
    }

    [HttpGet("facets")]
    [EnableRateLimiting(KnowledgeBasePublicRateLimitPolicies.Search)]
    public virtual Task<KBSearchResponseDto> SearchWithFacetsAsync(KBSearchInput input)
    {
        return _searchAppService.SearchWithFacetsAsync(input);
    }

    [HttpPost("reindex")]
    public virtual Task ReindexAsync(KBSearchInput input)
    {
        return _searchAppService.ReindexAsync(input);
    }
}
