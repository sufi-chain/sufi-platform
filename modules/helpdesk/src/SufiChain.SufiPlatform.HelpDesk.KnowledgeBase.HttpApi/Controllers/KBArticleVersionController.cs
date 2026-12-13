using Microsoft.AspNetCore.Mvc;
using SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.Articles;
using SufiChain.SufiPlatform.Application.Dtos;
using SufiChain.SufiPlatform.AspNetCore.Mvc.Controllers;
using Volo.Abp;

namespace SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.Controllers;

[Area(KnowledgeBaseConsts.ModuleName)]
[RemoteService(Name = KnowledgeBaseConsts.ModuleName)]
[Route("api/helpdesk/kb/articles/{articleId:guid}/versions")]
public class KBArticleVersionController : SufiControllerBase, IKBArticleVersionAppService
{
    private readonly IKBArticleVersionAppService _versionAppService;

    public KBArticleVersionController(IKBArticleVersionAppService versionAppService)
    {
        _versionAppService = versionAppService;
    }

    [HttpGet]
    public virtual Task<PagedResultDto<KBArticleVersionListDto>> GetVersionsAsync(Guid articleId, PagedAndSortedResultRequestDto input)
    {
        return _versionAppService.GetVersionsAsync(articleId, input);
    }

    [HttpGet("{versionNumber:int}")]
    public virtual Task<KBArticleVersionDto> GetVersionAsync(Guid articleId, int versionNumber)
    {
        return _versionAppService.GetVersionAsync(articleId, versionNumber);
    }

    [HttpPost("compare")]
    public virtual Task<CompareVersionsDto> CompareVersionsAsync(Guid articleId, CompareKBArticleVersionsInput input)
    {
        return _versionAppService.CompareVersionsAsync(articleId, input);
    }

    [HttpPost("{versionNumber:int}/restore")]
    public virtual Task<KBArticleVersionDto> RestoreAsync(Guid articleId, int versionNumber)
    {
        return _versionAppService.RestoreAsync(articleId, versionNumber);
    }
}
