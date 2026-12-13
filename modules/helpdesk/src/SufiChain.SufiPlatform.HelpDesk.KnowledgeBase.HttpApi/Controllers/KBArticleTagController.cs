using Microsoft.AspNetCore.Mvc;
using SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.Tags;
using SufiChain.SufiPlatform.AspNetCore.Mvc.Controllers;
using SufiChain.SufiPlatform.Tags.Tags;
using Volo.Abp;

namespace SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.Controllers;

[Area(KnowledgeBaseConsts.ModuleName)]
[RemoteService(Name = KnowledgeBaseConsts.ModuleName)]
[Route("api/helpdesk/kb/articles/{articleId:guid}/tags")]
public class KBArticleTagController : SufiControllerBase
{
    private readonly IKBArticleTagAppService _kbArticleTagAppService;

    public KBArticleTagController(IKBArticleTagAppService kbArticleTagAppService)
    {
        _kbArticleTagAppService = kbArticleTagAppService;
    }

    [HttpGet]
    public virtual Task<List<TagDto>> GetTagsAsync(Guid articleId)
    {
        return _kbArticleTagAppService.GetTagsAsync(articleId);
    }

    [HttpPost("{tagId:guid}")]
    public virtual Task AssignAsync(Guid articleId, Guid tagId)
    {
        return _kbArticleTagAppService.AssignAsync(articleId, tagId);
    }

    [HttpDelete("{tagId:guid}")]
    public virtual Task UnassignAsync(Guid articleId, Guid tagId)
    {
        return _kbArticleTagAppService.UnassignAsync(articleId, tagId);
    }

    [HttpPut("sync")]
    public virtual Task SyncTagsAsync(Guid articleId, SyncKBArticleTagsInput input)
    {
        return _kbArticleTagAppService.SyncTagsAsync(articleId, input);
    }
}

