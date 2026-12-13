namespace SufiChain.SufiPlatform.HelpDesk.Projects;

public interface IProjectAiWorkspaceAssignmentCacheInvalidator
{
    Task InvalidateAsync(Guid projectId, CancellationToken cancellationToken = default);
}
