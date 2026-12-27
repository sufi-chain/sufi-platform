using Microsoft.AspNetCore.Authorization;
using SufiChain.SufiPlatform.SufiWorks;
using SufiChain.SufiPlatform.SufiWorks.Permissions;
using SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;
using SufiChain.SufiPlatform.Application.Services;

namespace SufiChain.SufiPlatform.SufiWorks.Projects;

public class HelpDeskProjectAiWorkspaceAssignmentAppService :
    SufiApplicationService,
    IHelpDeskProjectAiWorkspaceAssignmentAppService
{
    private readonly IProjectAiWorkspaceAssignmentRepository _assignmentRepository;
    private readonly IProjectAiWorkspaceAssignmentCacheInvalidator _cacheInvalidator;
    private readonly IHooshvareDefinitionAppService _hooshvareDefinitionAppService;
    private readonly HelpDeskProjectAiWorkspaceAssignmentDtoMapper _assignmentDtoMapper;

    public HelpDeskProjectAiWorkspaceAssignmentAppService(
        IProjectAiWorkspaceAssignmentRepository assignmentRepository,
        IProjectAiWorkspaceAssignmentCacheInvalidator cacheInvalidator,
        IHooshvareDefinitionAppService hooshvareDefinitionAppService,
        HelpDeskProjectAiWorkspaceAssignmentDtoMapper assignmentDtoMapper)
    {
        _assignmentRepository = assignmentRepository;
        _cacheInvalidator = cacheInvalidator;
        _hooshvareDefinitionAppService = hooshvareDefinitionAppService;
        _assignmentDtoMapper = assignmentDtoMapper;
    }

    [Authorize(HelpDeskPermissions.Projects.ManageAIWorkspaces)]
    public virtual async Task<List<HelpDeskProjectAiWorkspaceAssignmentDto>> GetListAsync(Guid projectId)
    {
        await HelpDeskProjectAccessLookup.EnsureAsync(LazyServiceProvider, projectId);
        var assignments = await _assignmentRepository.GetListByProjectAsync(projectId);
        return await _assignmentDtoMapper.MapListAsync(assignments.OrderBy(x => x.Purpose));
    }

    [Authorize(HelpDeskPermissions.Projects.ManageAIWorkspaces)]
    public virtual async Task<HelpDeskProjectAiWorkspaceAssignmentDto> SetAsync(
        Guid projectId,
        SetHelpDeskProjectAiWorkspaceAssignmentDto input)
    {
        await HelpDeskProjectAccessLookup.EnsureAsync(LazyServiceProvider, projectId);
        var hooshvare = await _hooshvareDefinitionAppService.GetAsync(input.HooshvareId);
        var assignment = await _assignmentRepository.FindAsync(projectId, input.Purpose);

        if (assignment == null)
        {
            assignment = new ProjectAiWorkspaceAssignment(
                GuidGenerator.Create(),
                projectId,
                input.Purpose,
                hooshvare.Id,
                hooshvare.DisplayName,
                CurrentTenant.Id);

            await _assignmentRepository.InsertAsync(assignment);
        }
        else
        {
            assignment.SetHooshvareReference(hooshvare.Id, hooshvare.DisplayName);
            await _assignmentRepository.UpdateAsync(assignment);
        }

        await _cacheInvalidator.InvalidateAsync(projectId);

        return await _assignmentDtoMapper.MapAsync(assignment);
    }

    [Authorize(HelpDeskPermissions.Projects.ManageAIWorkspaces)]
    public virtual async Task DeleteAsync(Guid projectId, HelpDeskAiWorkspacePurpose purpose)
    {
        await HelpDeskProjectAccessLookup.EnsureAsync(LazyServiceProvider, projectId);
        var assignment = await _assignmentRepository.FindAsync(projectId, purpose);
        if (assignment != null)
        {
            await _assignmentRepository.DeleteAsync(assignment);
            await _cacheInvalidator.InvalidateAsync(projectId);
        }
    }

}
