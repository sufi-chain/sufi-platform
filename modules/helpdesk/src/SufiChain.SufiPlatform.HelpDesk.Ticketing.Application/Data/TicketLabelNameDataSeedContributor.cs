using SufiChain.SufiPlatform.HelpDesk.Ticketing.Collaboration;
using Volo.Abp.Data;
using Volo.Abp.DependencyInjection;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Uow;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Data;

/// <summary>
/// Backfills ticket label search text for rows created before LabelNames existed.
/// The HelpDeskV13_L13Jql migration adds the column and does not copy tag links.
/// </summary>
public class TicketLabelNameDataSeedContributor : IDataSeedContributor, ITransientDependency
{
    private readonly TicketLabelNameBackfill _backfill;
    private readonly ICurrentTenant _currentTenant;

    public TicketLabelNameDataSeedContributor(TicketLabelNameBackfill backfill, ICurrentTenant currentTenant)
    {
        _backfill = backfill;
        _currentTenant = currentTenant;
    }

    [UnitOfWork]
    public virtual async Task SeedAsync(DataSeedContext context)
    {
        using (_currentTenant.Change(context?.TenantId))
        {
            await _backfill.FillMissingAsync();
        }
    }
}
