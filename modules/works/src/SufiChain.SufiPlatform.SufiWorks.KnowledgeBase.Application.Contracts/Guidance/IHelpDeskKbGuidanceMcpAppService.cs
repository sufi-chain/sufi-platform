using Volo.Abp.Application.Services;

namespace SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Guidance;

public interface IHelpDeskKbGuidanceMcpAppService : IApplicationService
{
    Task<ProjectGuidanceResultDto> SearchProjectGuidanceAsync(SearchProjectGuidanceInput input);
}
