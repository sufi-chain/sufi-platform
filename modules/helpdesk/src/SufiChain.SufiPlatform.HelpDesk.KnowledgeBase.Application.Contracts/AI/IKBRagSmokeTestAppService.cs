using SufiChain.SufiPlatform.Application.Services;

namespace SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.AI;

public interface IKBRagSmokeTestAppService : IApplicationService
{
    Task<KBFeatureReadinessSmokeTestDto> RunAsync(Guid projectId, Guid articleId, string query);
}
