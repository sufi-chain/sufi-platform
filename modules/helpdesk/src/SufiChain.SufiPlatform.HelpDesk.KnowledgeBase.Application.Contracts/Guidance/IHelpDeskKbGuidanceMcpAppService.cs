using Volo.Abp.Application.Services;

namespace SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.Guidance;

public interface IHelpDeskKbGuidanceMcpAppService : IApplicationService
{
    Task<ProjectGuidanceResultDto> SearchProjectGuidanceAsync(SearchProjectGuidanceInput input);
}
