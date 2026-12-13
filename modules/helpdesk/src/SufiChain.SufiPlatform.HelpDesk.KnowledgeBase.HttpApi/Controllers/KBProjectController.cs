using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.Projects;
using SufiChain.SufiPlatform.Application.Dtos;
using SufiChain.SufiPlatform.AspNetCore.Mvc.Controllers;
using Volo.Abp;

namespace SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.Controllers;

[Area(KnowledgeBaseConsts.ModuleName)]
[RemoteService(Name = KnowledgeBaseConsts.ModuleName)]
[Route("api/helpdesk/kb/projects")]
public class KBProjectController : SufiControllerBase, IKBProjectAppService
{
    private readonly IKBProjectAppService _projectAppService;

    public KBProjectController(IKBProjectAppService projectAppService)
    {
        _projectAppService = projectAppService;
    }

    [HttpGet("{id:guid}")]
    public virtual Task<KBProjectDto> GetAsync(Guid id) => _projectAppService.GetAsync(id);

    [HttpGet("public/{id:guid}")]
    [EnableRateLimiting(KnowledgeBasePublicRateLimitPolicies.Search)]
    public virtual Task<KBPublicProjectDto> GetPublicAsync(Guid id) => _projectAppService.GetPublicAsync(id);

    [HttpGet("public/default")]
    [EnableRateLimiting(KnowledgeBasePublicRateLimitPolicies.Search)]
    public virtual Task<KBPublicProjectDto> GetDefaultPublicAsync() => _projectAppService.GetDefaultPublicAsync();

    [HttpGet("public/by-slug/{slug}")]
    [EnableRateLimiting(KnowledgeBasePublicRateLimitPolicies.Search)]
    public virtual Task<KBPublicProjectDto> GetPublicBySlugAsync(string slug) => _projectAppService.GetPublicBySlugAsync(slug);

    [HttpGet]
    public virtual Task<PagedResultDto<KBProjectListDto>> GetListAsync(GetKBProjectsInput input) => _projectAppService.GetListAsync(input);
}
