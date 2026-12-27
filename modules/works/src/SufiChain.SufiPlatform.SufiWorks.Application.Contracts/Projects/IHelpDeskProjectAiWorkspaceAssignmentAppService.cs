using SufiChain.SufiPlatform.SufiWorks;
using SufiChain.SufiPlatform.Application.Services;

namespace SufiChain.SufiPlatform.SufiWorks.Projects;

public interface IHelpDeskProjectAiWorkspaceAssignmentAppService : IApplicationService
{
    Task<List<HelpDeskProjectAiWorkspaceAssignmentDto>> GetListAsync(Guid projectId);

    Task<HelpDeskProjectAiWorkspaceAssignmentDto> SetAsync(
        Guid projectId,
        SetHelpDeskProjectAiWorkspaceAssignmentDto input);

    Task DeleteAsync(Guid projectId, HelpDeskAiWorkspacePurpose purpose);
}
