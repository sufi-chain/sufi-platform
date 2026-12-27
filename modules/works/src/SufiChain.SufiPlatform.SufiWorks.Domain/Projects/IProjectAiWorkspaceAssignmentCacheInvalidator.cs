namespace SufiChain.SufiPlatform.SufiWorks.Projects;

public interface IProjectAiWorkspaceAssignmentCacheInvalidator
{
    Task InvalidateAsync(Guid projectId, CancellationToken cancellationToken = default);
}
