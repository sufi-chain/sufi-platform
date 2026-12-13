using SufiChain.SufiPlatform.HelpDesk.Ticketing.Links;
using Volo.Abp.Data;
using Volo.Abp.DependencyInjection;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Uow;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Data;

public class TicketIssueLinkTypeDataSeedContributor : IDataSeedContributor, ITransientDependency
{
    private readonly TicketIssueLinkTypeSeeder _seeder;
    private readonly ICurrentTenant _currentTenant;

    public TicketIssueLinkTypeDataSeedContributor(TicketIssueLinkTypeSeeder seeder, ICurrentTenant currentTenant)
    {
        _seeder = seeder;
        _currentTenant = currentTenant;
    }

    [UnitOfWork]
    public virtual async Task SeedAsync(DataSeedContext context)
    {
        using (_currentTenant.Change(context?.TenantId))
        {
            await _seeder.EnsureAsync(context?.TenantId);
        }
    }
}
