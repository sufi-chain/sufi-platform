using Microsoft.AspNetCore.Mvc;
using SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.AI;
using SufiChain.SufiPlatform.AspNetCore.Mvc.Controllers;
using Volo.Abp;

namespace SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.Controllers;

[Area(KnowledgeBaseConsts.ModuleName)]
[RemoteService(Name = KnowledgeBaseConsts.ModuleName)]
[Route("api/helpdesk/kb/ai/rag-smoke-test")]
public class KBRagSmokeTestController : SufiControllerBase, IKBRagSmokeTestAppService
{
    private readonly IKBRagSmokeTestAppService _ragSmokeTestAppService;

    public KBRagSmokeTestController(IKBRagSmokeTestAppService ragSmokeTestAppService)
    {
        _ragSmokeTestAppService = ragSmokeTestAppService;
    }

    [HttpPost("projects/{projectId:guid}/articles/{articleId:guid}")]
    public virtual Task<KBFeatureReadinessSmokeTestDto> RunAsync(Guid projectId, Guid articleId, string query)
    {
        return _ragSmokeTestAppService.RunAsync(projectId, articleId, query);
    }
}
