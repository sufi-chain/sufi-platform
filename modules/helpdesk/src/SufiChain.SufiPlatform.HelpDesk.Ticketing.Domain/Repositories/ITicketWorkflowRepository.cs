using SufiChain.SufiPlatform.HelpDesk.Ticketing.Workflows;
using Volo.Abp.Domain.Repositories;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Repositories;

public interface ITicketWorkflowRepository : IRepository<TicketWorkflow, Guid>
{
    Task<TicketWorkflow?> FindDefaultTemplateAsync(CancellationToken cancellationToken = default);

    Task<TicketWorkflow?> FindTemplateByKindAsync(TicketWorkflowTemplateKind kind, CancellationToken cancellationToken = default);

    Task<TicketWorkflow?> FindDefaultForProjectAsync(Guid projectId, CancellationToken cancellationToken = default);

    Task<TicketWorkflow?> FindByStatusIdAsync(Guid statusId, CancellationToken cancellationToken = default);

    Task<List<TicketWorkflowStatus>> GetStatusesByIdsAsync(IReadOnlyCollection<Guid> statusIds, CancellationToken cancellationToken = default);

    Task<List<TicketWorkflow>> GetListWithDetailsAsync(CancellationToken cancellationToken = default);

    Task<long> CountTicketsInStatusAsync(Guid statusId, CancellationToken cancellationToken = default);
}
