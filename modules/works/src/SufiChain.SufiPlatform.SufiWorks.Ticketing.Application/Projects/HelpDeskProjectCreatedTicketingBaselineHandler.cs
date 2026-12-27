using SufiChain.SufiPlatform.SufiWorks.Projects;
using Volo.Abp.DependencyInjection;
using Volo.Abp.EventBus.Distributed;
using Volo.Abp.Uow;

namespace SufiChain.SufiPlatform.SufiWorks.Ticketing.Projects;

/// <summary>
/// When a HelpDesk project is created, seed SLA, routing, the default workflow, and any lane defaults.
/// </summary>
public class HelpDeskProjectCreatedTicketingBaselineHandler :
    IDistributedEventHandler<HelpDeskProjectCreatedEto>,
    ITransientDependency
{
    private readonly IHelpDeskProjectCreatedBaseline _baseline;

    public HelpDeskProjectCreatedTicketingBaselineHandler(IHelpDeskProjectCreatedBaseline baseline)
    {
        _baseline = baseline;
    }

    [UnitOfWork]
    public virtual Task HandleEventAsync(HelpDeskProjectCreatedEto eventData) =>
        _baseline.EnsureAsync(eventData.ProjectId, eventData.Name, eventData.TenantId);
}
