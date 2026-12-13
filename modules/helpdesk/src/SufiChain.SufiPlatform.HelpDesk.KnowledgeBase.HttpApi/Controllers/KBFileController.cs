using Microsoft.AspNetCore.Mvc;
using SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.Files;
using SufiChain.SufiPlatform.AspNetCore.Mvc.Controllers;
using Volo.Abp;

namespace SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.Controllers;

[Area(KnowledgeBaseConsts.ModuleName)]
[RemoteService(Name = KnowledgeBaseConsts.ModuleName)]
[Route("api/helpdesk/kb/files")]
public class KBFileController : SufiControllerBase, IKBFileAppService
{
    private readonly IKBFileAppService _fileAppService;

    public KBFileController(IKBFileAppService fileAppService)
    {
        _fileAppService = fileAppService;
    }

    [HttpPost]
    [Route("upload")]
    public virtual Task<KBArticleAttachmentDto> UploadAsync(KBFileUploadInput input)
    {
        return _fileAppService.UploadAsync(input);
    }

    [HttpPost]
    [Route("attach-existing")]
    public virtual Task<KBArticleAttachmentDto> AttachExistingAsync(KBFileAttachExistingInput input)
    {
        return _fileAppService.AttachExistingAsync(input);
    }

    [HttpGet]
    [Route("{id}")]
    public virtual Task<KBArticleAttachmentDto> GetAsync(Guid id)
    {
        return _fileAppService.GetAsync(id);
    }

    [HttpDelete]
    [Route("{articleId}/{fileId}")]
    public virtual Task DeleteAsync(Guid articleId, Guid fileId)
    {
        return _fileAppService.DeleteAsync(articleId, fileId);
    }
}
