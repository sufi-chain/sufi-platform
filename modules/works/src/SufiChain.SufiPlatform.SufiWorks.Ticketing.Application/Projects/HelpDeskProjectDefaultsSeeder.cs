using SufiChain.SufiPlatform.SufiWorks.Ticketing.Workflows;
using Volo.Abp.DependencyInjection;

namespace SufiChain.SufiPlatform.SufiWorks.Ticketing.Projects;

/// <summary>
/// Seeds the workflow every HelpDesk project needs, then any lane-specific defaults.
/// SLA, routing, and work queues stay in <c>TicketingBaselineService</c>.
/// A default board (V13B) and default issue types (L-C1) plug in through
/// <see cref="IHelpDeskProjectDefaultsContributor"/> when those models are on dev.
/// </summary>
public class HelpDeskProjectDefaultsSeeder : ITransientDependency
{
    private readonly ProjectDefaultWorkflowSeeder _workflows;
    private readonly IEnumerable<IHelpDeskProjectDefaultsContributor> _contributors;

    public HelpDeskProjectDefaultsSeeder(
        ProjectDefaultWorkflowSeeder workflows,
        IEnumerable<IHelpDeskProjectDefaultsContributor> contributors)
    {
        _workflows = workflows;
        _contributors = contributors;
    }

    public virtual async Task EnsureAsync(
        Guid projectId,
        string projectName,
        Guid? tenantId,
        CancellationToken cancellationToken = default)
    {
        await _workflows.EnsureAsync(projectId, tenantId, cancellationToken);
        foreach (var contributor in _contributors)
        {
            await contributor.EnsureAsync(
                new HelpDeskProjectDefaultsRequest
                {
                    ProjectId = projectId,
                    ProjectName = projectName ?? string.Empty,
                    TenantId = tenantId
                },
                cancellationToken);
        }
    }
}
