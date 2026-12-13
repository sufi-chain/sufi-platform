using Microsoft.EntityFrameworkCore;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Repositories;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Tickets;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Workflows;
using Volo.Abp.Domain.Repositories.EntityFrameworkCore;
using Volo.Abp.EntityFrameworkCore;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.EntityFrameworkCore.Repositories;

public class EfCoreTicketWorkflowRepository :
    EfCoreRepository<ITicketingDbContext, TicketWorkflow, Guid>,
    ITicketWorkflowRepository
{
    public EfCoreTicketWorkflowRepository(IDbContextProvider<ITicketingDbContext> dbContextProvider)
        : base(dbContextProvider)
    {
    }

    public override async Task<IQueryable<TicketWorkflow>> WithDetailsAsync()
    {
        return (await GetQueryableAsync()).Include(workflow => workflow.Statuses).Include(workflow => workflow.Transitions);
    }

    public virtual async Task<TicketWorkflow?> FindDefaultTemplateAsync(CancellationToken cancellationToken = default)
    {
        return await (await WithDetailsAsync())
            .FirstOrDefaultAsync(workflow => workflow.ProjectId == null && workflow.IsDefault, GetCancellationToken(cancellationToken));
    }

    public virtual async Task<TicketWorkflow?> FindTemplateByKindAsync(TicketWorkflowTemplateKind kind, CancellationToken cancellationToken = default)
    {
        return await (await WithDetailsAsync())
            .FirstOrDefaultAsync(workflow => workflow.ProjectId == null && workflow.TemplateKind == kind, GetCancellationToken(cancellationToken));
    }

    public virtual async Task<TicketWorkflow?> FindDefaultForProjectAsync(Guid projectId, CancellationToken cancellationToken = default)
    {
        return await (await WithDetailsAsync())
            .FirstOrDefaultAsync(workflow => workflow.ProjectId == projectId && workflow.IsDefault, GetCancellationToken(cancellationToken));
    }

    public virtual async Task<TicketWorkflow?> FindByStatusIdAsync(Guid statusId, CancellationToken cancellationToken = default)
    {
        return await (await WithDetailsAsync())
            .FirstOrDefaultAsync(workflow => workflow.Statuses.Any(status => status.Id == statusId), GetCancellationToken(cancellationToken));
    }

    public virtual async Task<List<TicketWorkflowStatus>> GetStatusesByIdsAsync(IReadOnlyCollection<Guid> statusIds, CancellationToken cancellationToken = default)
    {
        if (statusIds.Count == 0)
        {
            return [];
        }

        var db = await GetDbContextAsync();
        return await db.Set<TicketWorkflowStatus>()
            .Where(status => statusIds.Contains(status.Id))
            .ToListAsync(GetCancellationToken(cancellationToken));
    }

    public virtual async Task<List<TicketWorkflow>> GetListWithDetailsAsync(CancellationToken cancellationToken = default)
    {
        return await (await WithDetailsAsync()).OrderBy(workflow => workflow.Name).ToListAsync(GetCancellationToken(cancellationToken));
    }

    public virtual async Task<long> CountTicketsInStatusAsync(Guid statusId, CancellationToken cancellationToken = default)
    {
        var db = await GetDbContextAsync();
        return await db.Set<Ticket>().LongCountAsync(ticket => ticket.WorkflowStatusId == statusId, GetCancellationToken(cancellationToken));
    }
}
