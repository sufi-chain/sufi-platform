using Volo.Abp.Data;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Uow;

namespace SufiChain.SufiPlatform.SufiWorks.Ticketing.Data;

/// <summary>
/// Seeds global ticketing baseline (OUs, queues, SLA, routing, priority) and per-project rules
/// for any HelpDesk projects already present.
/// </summary>
public class TicketingBaselineDataSeedContributor : IDataSeedContributor, ITransientDependency
{
    private readonly TicketingBaselineService _baselineService;

    public TicketingBaselineDataSeedContributor(TicketingBaselineService baselineService)
    {
        _baselineService = baselineService;
    }

    [UnitOfWork]
    public virtual Task SeedAsync(DataSeedContext context)
        => _baselineService.EnsureAllAsync(context.TenantId);
}
