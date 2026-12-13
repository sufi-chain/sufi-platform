using Microsoft.AspNetCore.Mvc;
using SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.Storage;
using SufiChain.SufiPlatform.AspNetCore.Mvc.Controllers;
using Volo.Abp;

namespace SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.Controllers;

[Area(KnowledgeBaseConsts.ModuleName)]
[RemoteService(Name = KnowledgeBaseConsts.ModuleName)]
[Route("api/helpdesk/kb/storage")]
public class KBStorageAdminController : SufiControllerBase, IKBStorageAdminAppService
{
    private readonly IKBStorageAdminAppService _storageAdminAppService;

    public KBStorageAdminController(IKBStorageAdminAppService storageAdminAppService)
    {
        _storageAdminAppService = storageAdminAppService;
    }

    [HttpGet("status")]
    public virtual Task<KBStorageStatusDto> GetStatusAsync([FromQuery] Guid? projectId = null) =>
        _storageAdminAppService.GetStatusAsync(projectId);

    [HttpPost("branches")]
    public virtual Task<KBStorageStatusDto> CreateBranchAsync(CreateGitBranchInput input) => _storageAdminAppService.CreateBranchAsync(input);

    [HttpPost("tags")]
    public virtual Task<KBStorageStatusDto> CreateTagAsync(CreateGitTagInput input) => _storageAdminAppService.CreateTagAsync(input);
}
