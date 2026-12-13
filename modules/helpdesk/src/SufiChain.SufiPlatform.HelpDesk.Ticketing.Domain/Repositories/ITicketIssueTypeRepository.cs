using SufiChain.SufiPlatform.HelpDesk.Ticketing.IssueTypes;
using Volo.Abp.Domain.Repositories;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Repositories;

public interface ITicketIssueTypeRepository : IRepository<TicketIssueType, Guid>
{
    Task<TicketIssueType?> FindByProjectKeyAsync(Guid projectId, string key, CancellationToken cancellationToken = default);

    Task<List<TicketIssueType>> GetListByProjectAsync(Guid projectId, CancellationToken cancellationToken = default);
}
