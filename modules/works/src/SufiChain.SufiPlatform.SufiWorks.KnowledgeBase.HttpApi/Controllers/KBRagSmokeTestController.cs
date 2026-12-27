using Microsoft.AspNetCore.Mvc;
using SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.AI;
using SufiChain.SufiPlatform.AspNetCore.Mvc.Controllers;
using Volo.Abp;

namespace SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Controllers;

[Area(KnowledgeBaseConsts.ModuleName)]
[RemoteService(Name = KnowledgeBaseConsts.ModuleName)]
[Route("api/works/kb/ai/rag-smoke-test")]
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
