using MongoDB.Driver;
using MongoDB.Driver.Linq;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.MongoDB;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Repositories;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Tickets;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Workflows;
using Volo.Abp.Domain.Repositories.MongoDB;
using Volo.Abp.MongoDB;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Repositories;

public class MongoTicketWorkflowRepository :
    MongoDbRepository<ITicketingMongoDbContext, TicketWorkflow, Guid>,
    ITicketWorkflowRepository
{
    public MongoTicketWorkflowRepository(IMongoDbContextProvider<ITicketingMongoDbContext> dbContextProvider)
        : base(dbContextProvider)
    {
    }

    public virtual async Task<TicketWorkflow?> FindDefaultTemplateAsync(CancellationToken cancellationToken = default)
    {
        return await (await GetQueryableAsync(GetCancellationToken(cancellationToken)))
            .FirstOrDefaultAsync(workflow => workflow.ProjectId == null && workflow.IsDefault, GetCancellationToken(cancellationToken));
    }

    public virtual async Task<TicketWorkflow?> FindTemplateByKindAsync(TicketWorkflowTemplateKind kind, CancellationToken cancellationToken = default)
    {
        return await (await GetQueryableAsync(GetCancellationToken(cancellationToken)))
            .FirstOrDefaultAsync(workflow => workflow.ProjectId == null && workflow.TemplateKind == kind, GetCancellationToken(cancellationToken));
    }

    public virtual async Task<TicketWorkflow?> FindDefaultForProjectAsync(Guid projectId, CancellationToken cancellationToken = default)
    {
        return await (await GetQueryableAsync(GetCancellationToken(cancellationToken)))
            .FirstOrDefaultAsync(workflow => workflow.ProjectId == projectId && workflow.IsDefault, GetCancellationToken(cancellationToken));
    }

    public virtual async Task<TicketWorkflow?> FindByStatusIdAsync(Guid statusId, CancellationToken cancellationToken = default)
    {
        return await (await GetQueryableAsync(GetCancellationToken(cancellationToken)))
            .FirstOrDefaultAsync(workflow => workflow.Statuses.Any(status => status.Id == statusId), GetCancellationToken(cancellationToken));
    }

    public virtual async Task<List<TicketWorkflowStatus>> GetStatusesByIdsAsync(IReadOnlyCollection<Guid> statusIds, CancellationToken cancellationToken = default)
    {
        if (statusIds.Count == 0)
        {
            return [];
        }

        var workflows = await GetListAsync(cancellationToken: GetCancellationToken(cancellationToken));
        return workflows.SelectMany(workflow => workflow.Statuses).Where(status => statusIds.Contains(status.Id)).ToList();
    }

    public virtual Task<List<TicketWorkflow>> GetListWithDetailsAsync(CancellationToken cancellationToken = default)
        => GetListAsync(cancellationToken: GetCancellationToken(cancellationToken));

    public virtual async Task<long> CountTicketsInStatusAsync(Guid statusId, CancellationToken cancellationToken = default)
    {
        var db = await GetDbContextAsync();
        return await db.Tickets.Find(ticket => ticket.WorkflowStatusId == statusId)
            .CountDocumentsAsync(GetCancellationToken(cancellationToken));
    }
}
