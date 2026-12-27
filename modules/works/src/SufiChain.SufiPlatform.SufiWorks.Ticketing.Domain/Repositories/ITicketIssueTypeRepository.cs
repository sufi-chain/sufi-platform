using SufiChain.SufiPlatform.SufiWorks.Ticketing.IssueTypes;
using Volo.Abp.Domain.Repositories;

namespace SufiChain.SufiPlatform.SufiWorks.Ticketing.Repositories;

public interface ITicketIssueTypeRepository : IRepository<TicketIssueType, Guid>
{
    Task<TicketIssueType?> FindByProjectKeyAsync(Guid projectId, string key, CancellationToken cancellationToken = default);

    Task<List<TicketIssueType>> GetListByProjectAsync(Guid projectId, CancellationToken cancellationToken = default);
}
