using Microsoft.AspNetCore.Mvc;
using SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Files;
using SufiChain.SufiPlatform.AspNetCore.Mvc.Controllers;
using Volo.Abp;

namespace SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Controllers;

[Area(KnowledgeBaseConsts.ModuleName)]
[RemoteService(Name = KnowledgeBaseConsts.ModuleName)]
[Route("api/works/kb/files/import")]
public class KBFileImportController : SufiControllerBase, IKBFileImportService
{
    private readonly IKBFileImportService _fileImportService;

    public KBFileImportController(IKBFileImportService fileImportService)
    {
        _fileImportService = fileImportService;
    }

    [HttpPost]
    public virtual Task<KBImportedFileDto> ImportFileAsync(KBFileImportInput input)
    {
        return _fileImportService.ImportFileAsync(input);
    }

    [HttpGet]
    [Route("{fileId}/markdown")]
    public virtual Task<string> ConvertToMarkdownAsync(Guid fileId)
    {
        return _fileImportService.ConvertToMarkdownAsync(fileId);
    }
}
