using SufiChain.SufiPlatform.SufiWorks.Projects;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Data;
using Volo.Abp.DependencyInjection;

namespace SufiChain.SufiPlatform.SufiWorks.Ticketing.Projects;

public class HelpDeskProjectCreatedBaseline : IHelpDeskProjectCreatedBaseline, ITransientDependency
{
    private readonly TicketingBaselineService _baselineService;
    private readonly HelpDeskProjectDefaultsSeeder _defaults;

    public HelpDeskProjectCreatedBaseline(
        TicketingBaselineService baselineService,
        HelpDeskProjectDefaultsSeeder defaults)
    {
        _baselineService = baselineService;
        _defaults = defaults;
    }

    public virtual async Task EnsureAsync(
        Guid projectId,
        string projectName,
        Guid? tenantId,
        CancellationToken cancellationToken = default)
    {
        await _baselineService.EnsureProjectAsync(projectId, projectName, tenantId, cancellationToken);
        await _defaults.EnsureAsync(projectId, projectName, tenantId, cancellationToken);
    }
}
