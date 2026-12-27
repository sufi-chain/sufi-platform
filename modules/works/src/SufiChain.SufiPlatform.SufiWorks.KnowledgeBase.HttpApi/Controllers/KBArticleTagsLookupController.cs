using Microsoft.AspNetCore.Mvc;
using SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Tags;
using SufiChain.SufiPlatform.AspNetCore.Mvc.Controllers;
using SufiChain.SufiPlatform.Tags.Tags;
using Volo.Abp;

namespace SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Controllers;

[Area(KnowledgeBaseConsts.ModuleName)]
[RemoteService(Name = KnowledgeBaseConsts.ModuleName)]
[Route("api/works/kb/tags")]
public class KBArticleTagsLookupController : SufiControllerBase
{
    private readonly IKBArticleTagAppService _kbArticleTagAppService;

    public KBArticleTagsLookupController(IKBArticleTagAppService kbArticleTagAppService)
    {
        _kbArticleTagAppService = kbArticleTagAppService;
    }

    [HttpGet("search")]
    public virtual Task<List<TagDto>> SearchAsync([FromQuery] SearchKBArticleTagsInput input)
    {
        return _kbArticleTagAppService.SearchAsync(input);
    }

    [HttpPost]
    public virtual Task<TagDto> CreateTagAsync(CreateKBArticleTagDto input)
    {
        return _kbArticleTagAppService.CreateTagAsync(input);
    }
}
