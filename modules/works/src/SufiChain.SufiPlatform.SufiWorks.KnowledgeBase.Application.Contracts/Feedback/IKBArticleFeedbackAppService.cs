using SufiChain.SufiPlatform.Application.Services;

namespace SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Feedback;

public interface IKBArticleFeedbackAppService : IApplicationService
{
    Task<KBArticleFeedbackResultDto> CreateAsync(CreateKBArticleFeedbackDto input);
}
