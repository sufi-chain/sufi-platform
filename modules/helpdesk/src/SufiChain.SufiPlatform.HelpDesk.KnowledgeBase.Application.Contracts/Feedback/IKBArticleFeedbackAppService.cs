using SufiChain.SufiPlatform.Application.Services;

namespace SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.Feedback;

public interface IKBArticleFeedbackAppService : IApplicationService
{
    Task<KBArticleFeedbackResultDto> CreateAsync(CreateKBArticleFeedbackDto input);
}
