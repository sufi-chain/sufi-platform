using SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;
using Volo.Abp.DependencyInjection;

namespace SufiChain.SufiPlatform.HelpDesk.Projects;

public class HelpDeskProjectAiWorkspaceAssignmentDtoMapper : ITransientDependency
{
    protected IHooshvareDefinitionRepository HooshvareRepository { get; }
    protected HooshvareBusinessLocalizationService BusinessLocalization { get; }
    protected IHooshvareWorkspaceResolver WorkspaceResolver { get; }

    public HelpDeskProjectAiWorkspaceAssignmentDtoMapper(
        IHooshvareDefinitionRepository hooshvareRepository,
        HooshvareBusinessLocalizationService businessLocalization,
        IHooshvareWorkspaceResolver workspaceResolver)
    {
        HooshvareRepository = hooshvareRepository;
        BusinessLocalization = businessLocalization;
        WorkspaceResolver = workspaceResolver;
    }

    public virtual async Task<List<HelpDeskProjectAiWorkspaceAssignmentDto>> MapListAsync(
        IEnumerable<ProjectAiWorkspaceAssignment> assignments,
        CancellationToken cancellationToken = default)
    {
        var assignmentList = assignments.ToList();
        if (assignmentList.Count == 0)
        {
            return [];
        }

        var hooshvares = await LoadHooshvaresAsync(assignmentList, cancellationToken);
        var items = new List<HelpDeskProjectAiWorkspaceAssignmentDto>(assignmentList.Count);

        foreach (var assignment in assignmentList)
        {
            items.Add(await MapAsync(assignment, hooshvares, cancellationToken));
        }

        return items;
    }

    public virtual async Task<HelpDeskProjectAiWorkspaceAssignmentDto> MapAsync(
        ProjectAiWorkspaceAssignment assignment,
        CancellationToken cancellationToken = default)
    {
        var hooshvares = await LoadHooshvaresAsync([assignment], cancellationToken);
        return await MapAsync(assignment, hooshvares, cancellationToken);
    }

    protected virtual async Task<Dictionary<Guid, HooshvareDefinition>> LoadHooshvaresAsync(
        IReadOnlyList<ProjectAiWorkspaceAssignment> assignments,
        CancellationToken cancellationToken)
    {
        var hooshvareIds = assignments
            .Select(x => x.HooshvareId)
            .Where(x => x != Guid.Empty)
            .Distinct()
            .ToList();

        var hooshvares = new Dictionary<Guid, HooshvareDefinition>(hooshvareIds.Count);
        foreach (var hooshvareId in hooshvareIds)
        {
            var hooshvare = await HooshvareRepository.FindByIdAsync(hooshvareId, cancellationToken);
            if (hooshvare != null)
            {
                hooshvares[hooshvareId] = hooshvare;
            }
        }

        return hooshvares;
    }

    protected virtual async Task<HelpDeskProjectAiWorkspaceAssignmentDto> MapAsync(
        ProjectAiWorkspaceAssignment assignment,
        IReadOnlyDictionary<Guid, HooshvareDefinition> hooshvares,
        CancellationToken cancellationToken)
    {
        var dto = new HelpDeskProjectAiWorkspaceAssignmentDto
        {
            Id = assignment.Id,
            ProjectId = assignment.ProjectId,
            Purpose = assignment.Purpose,
            HooshvareId = assignment.HooshvareId,
            HooshvareName = assignment.HooshvareName
        };

        if (!hooshvares.TryGetValue(assignment.HooshvareId, out var hooshvare))
        {
            dto.HooshvareName = BusinessLocalization.ResolveText(null, assignment.HooshvareName);
            return dto;
        }

        dto.HooshvareName = BusinessLocalization.ResolveDisplayName(hooshvare);
        dto.WorkspaceId = hooshvare.WorkspaceId;

        if (hooshvare.WorkspaceId != Guid.Empty)
        {
            var binding = await WorkspaceResolver.ResolveAsync(hooshvare.WorkspaceId, cancellationToken);
            dto.WorkspaceName = binding.WorkspaceName;
        }

        return dto;
    }
}
