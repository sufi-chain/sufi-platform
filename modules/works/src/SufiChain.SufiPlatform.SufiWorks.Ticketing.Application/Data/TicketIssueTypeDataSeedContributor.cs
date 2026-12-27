using SufiChain.SufiPlatform.SufiWorks.Projects;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.IssueTypes;
using Volo.Abp.Data;
using Volo.Abp.DependencyInjection;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Uow;

namespace SufiChain.SufiPlatform.SufiWorks.Ticketing.Data;

public class TicketIssueTypeDataSeedContributor : IDataSeedContributor, ITransientDependency
{
    private readonly IHelpDeskProjectRepository _projects;
    private readonly TicketIssueTypeDefaults _defaults;
    private readonly ICurrentTenant _currentTenant;

    public TicketIssueTypeDataSeedContributor(
        IHelpDeskProjectRepository projects,
        TicketIssueTypeDefaults defaults,
        ICurrentTenant currentTenant)
    {
        _projects = projects;
        _defaults = defaults;
        _currentTenant = currentTenant;
    }

    [UnitOfWork]
    public virtual async Task SeedAsync(DataSeedContext context)
    {
        using (_currentTenant.Change(context?.TenantId))
        {
            var projects = await _projects.GetListAsync();
            foreach (var project in projects)
            {
                await _defaults.EnsureAsync(project.Id);
            }
        }
    }
}
