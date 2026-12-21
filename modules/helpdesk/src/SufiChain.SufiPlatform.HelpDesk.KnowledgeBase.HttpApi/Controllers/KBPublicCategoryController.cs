using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.Categories;
using SufiChain.SufiPlatform.Menus.Menus;
using SufiChain.SufiPlatform.AspNetCore.Mvc.Controllers;
using Volo.Abp;

namespace SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.Controllers;

[Area(KnowledgeBaseConsts.ModuleName)]
[RemoteService(Name = KnowledgeBaseConsts.ModuleName)]
[Route("api/helpdesk/kb/public/projects/{projectId:guid}")]
[EnableRateLimiting(KnowledgeBasePublicRateLimitPolicies.Search)]
public class KBPublicCategoryController : SufiControllerBase, IKBPublicCategoryAppService
{
    private readonly IKBPublicCategoryAppService _categoryAppService;

    public KBPublicCategoryController(IKBPublicCategoryAppService categoryAppService)
    {
        _categoryAppService = categoryAppService;
    }

    [HttpGet("languages/{languageCode}/categories/tree")]
    public virtual Task<List<PublicMenuItemTreeDto>> GetCategoryTreeAsync(Guid projectId, string languageCode)
    {
        return _categoryAppService.GetCategoryTreeAsync(projectId, languageCode);
    }

    [HttpGet("categories/editor-tree")]
    public virtual Task<List<PublicMenuItemTreeDto>> GetEditorCategoryTreeAsync(Guid projectId)
    {
        return _categoryAppService.GetEditorCategoryTreeAsync(projectId);
    }
}
