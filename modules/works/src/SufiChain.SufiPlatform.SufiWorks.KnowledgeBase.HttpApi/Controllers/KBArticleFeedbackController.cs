using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Feedback;
using SufiChain.SufiPlatform.AspNetCore.Mvc.Controllers;
using Volo.Abp;

namespace SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Controllers;

[Area(KnowledgeBaseConsts.ModuleName)]
[RemoteService(Name = KnowledgeBaseConsts.ModuleName)]
[Route("api/works/kb/public/feedback")]
[EnableRateLimiting(KnowledgeBasePublicRateLimitPolicies.Write)]
public class KBArticleFeedbackController : SufiControllerBase, IKBArticleFeedbackAppService
{
    private readonly IKBArticleFeedbackAppService _feedbackAppService;

    public KBArticleFeedbackController(IKBArticleFeedbackAppService feedbackAppService)
    {
        _feedbackAppService = feedbackAppService;
    }

    [HttpPost]
    [AllowAnonymous]
    public virtual Task<KBArticleFeedbackResultDto> CreateAsync(CreateKBArticleFeedbackDto input)
    {
        return _feedbackAppService.CreateAsync(input);
    }
}
