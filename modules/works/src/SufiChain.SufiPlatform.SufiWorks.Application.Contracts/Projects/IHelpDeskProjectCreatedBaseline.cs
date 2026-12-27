namespace SufiChain.SufiPlatform.SufiWorks.Projects;

/// <summary>
/// Seeds the ticketing records a new HelpDesk project needs: SLA, routing, work queues, and the default workflow.
/// </summary>
public interface IHelpDeskProjectCreatedBaseline
{
    Task EnsureAsync(
        Guid projectId,
        string projectName,
        Guid? tenantId,
        CancellationToken cancellationToken = default);
}
