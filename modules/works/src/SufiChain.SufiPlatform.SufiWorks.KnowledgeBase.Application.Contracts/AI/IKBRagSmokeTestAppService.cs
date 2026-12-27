using SufiChain.SufiPlatform.Application.Services;

namespace SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.AI;

public interface IKBRagSmokeTestAppService : IApplicationService
{
    Task<KBFeatureReadinessSmokeTestDto> RunAsync(Guid projectId, Guid articleId, string query);
}
