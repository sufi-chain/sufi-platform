using SufiChain.SufiPlatform.HelpDesk.Projects;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Projects;
using Volo.Abp.Data;
using Volo.Abp.DependencyInjection;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Uow;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Data;

/// <summary>
/// Backfills project defaults for projects created before the seeder existed.
/// This is data seed, not a schema migration. Running it again is safe.
/// </summary>
public class HelpDeskProjectDefaultsDataSeedContributor : IDataSeedContributor, ITransientDependency
{
    private readonly IHelpDeskProjectRepository _projects;
    private readonly HelpDeskProjectDefaultsSeeder _defaults;
    private readonly ICurrentTenant _currentTenant;

    public HelpDeskProjectDefaultsDataSeedContributor(
        IHelpDeskProjectRepository projects,
        HelpDeskProjectDefaultsSeeder defaults,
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
            foreach (var project in projects.Where(project => project.TenantId == context?.TenantId))
            {
                await _defaults.EnsureAsync(project.Id, project.Name, project.TenantId);
            }
        }
    }
}
