using Volo.Abp.DependencyInjection;

namespace SufiChain.SufiPlatform.SufiWorks.Projects;

/// <summary>
/// Seeds default per-purpose hooshvare assignments for a HelpDesk project.
/// </summary>
public interface IHelpDeskProjectAiWorkspaceAssignmentInitializer : ITransientDependency
{
    Task EnsureDefaultAssignmentsAsync(
        Guid projectId,
        Guid? tenantId = null,
        CancellationToken cancellationToken = default);
}
