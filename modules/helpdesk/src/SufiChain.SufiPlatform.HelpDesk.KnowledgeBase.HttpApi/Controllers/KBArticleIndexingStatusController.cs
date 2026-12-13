using Microsoft.AspNetCore.Mvc;
using SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.Articles;
using SufiChain.SufiPlatform.AspNetCore.Mvc.Controllers;
using Volo.Abp;

namespace SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.Controllers;

[Area(KnowledgeBaseConsts.ModuleName)]
[RemoteService(Name = KnowledgeBaseConsts.ModuleName)]
[Route("api/helpdesk/kb/articles/indexing-status")]
public class KBArticleIndexingStatusController : SufiControllerBase, IKBArticleIndexingStatusAppService
{
    private readonly IKBArticleIndexingStatusAppService _indexingStatusAppService;

    public KBArticleIndexingStatusController(IKBArticleIndexingStatusAppService indexingStatusAppService)
    {
        _indexingStatusAppService = indexingStatusAppService;
    }

    [HttpGet("{articleId:guid}")]
    public virtual Task<KBArticleIndexingStatusDto> GetAsync(Guid articleId)
    {
        return _indexingStatusAppService.GetAsync(articleId);
    }

    [HttpPost("list")]
    public virtual Task<List<KBArticleIndexingStatusDto>> GetListAsync(GetKBArticleIndexingStatusInput input)
    {
        return _indexingStatusAppService.GetListAsync(input);
    }

    [HttpPost("{articleId:guid}/retry")]
    public virtual Task<KBArticleIndexingStatusDto> RetryAsync(Guid articleId)
    {
        return _indexingStatusAppService.RetryAsync(articleId);
    }
}
