using SufiChain.SufiPlatform.HelpDesk.Ticketing.Repositories;
using Volo.Abp.Data;
using Volo.Abp.DependencyInjection;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Uow;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Workflows;

public class DefaultServiceWorkflowDataSeedContributor : IDataSeedContributor, ITransientDependency
{
    private readonly ITicketWorkflowRepository _workflows;
    private readonly ICurrentTenant _currentTenant;
    private readonly TicketWorkflowStatusBackfillService _backfill;

    public DefaultServiceWorkflowDataSeedContributor(
        ITicketWorkflowRepository workflows,
        ICurrentTenant currentTenant,
        TicketWorkflowStatusBackfillService backfill)
    {
        _workflows = workflows;
        _currentTenant = currentTenant;
        _backfill = backfill;
    }

    [UnitOfWork]
    public virtual async Task SeedAsync(DataSeedContext context)
    {
        using (_currentTenant.Change(context?.TenantId))
        {
            if (await _workflows.FindDefaultTemplateAsync() == null)
            {
                var workflow = DefaultServiceWorkflowFactory.Create(context?.TenantId, Guid.NewGuid);
                await _workflows.InsertAsync(workflow, autoSave: true);
            }

            if (await _workflows.FindTemplateByKindAsync(TicketWorkflowTemplateKind.ScrumKanban) == null)
            {
                var kanban = ScrumKanbanWorkflowFactory.Create(context?.TenantId, Guid.NewGuid);
                await _workflows.InsertAsync(kanban, autoSave: true);
            }

            var workflows = await _workflows.GetListWithDetailsAsync();
            foreach (var workflow in workflows)
            {
                if (TicketWorkflowCategoryBackfill.Apply(workflow))
                {
                    await _workflows.UpdateAsync(workflow, autoSave: true);
                }
            }

            await _backfill.BackfillAsync(context?.TenantId);
        }
    }
}
