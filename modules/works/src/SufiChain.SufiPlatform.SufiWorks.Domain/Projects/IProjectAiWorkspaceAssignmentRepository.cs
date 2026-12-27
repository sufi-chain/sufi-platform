using Volo.Abp.Domain.Repositories;

namespace SufiChain.SufiPlatform.SufiWorks.Projects;

public interface IProjectAiWorkspaceAssignmentRepository : IRepository<ProjectAiWorkspaceAssignment, Guid>
{
    Task<ProjectAiWorkspaceAssignment?> FindAsync(
        Guid projectId,
        HelpDeskAiWorkspacePurpose purpose,
        CancellationToken cancellationToken = default);

    Task<List<ProjectAiWorkspaceAssignment>> GetListByProjectAsync(
        Guid projectId,
        CancellationToken cancellationToken = default);
}
