using Microsoft.EntityFrameworkCore;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.IssueTypes;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Repositories;
using Volo.Abp.Domain.Repositories.EntityFrameworkCore;
using Volo.Abp.EntityFrameworkCore;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.EntityFrameworkCore.Repositories;

public class EfCoreTicketIssueTypeRepository :
    EfCoreRepository<ITicketingDbContext, TicketIssueType, Guid>,
    ITicketIssueTypeRepository
{
    public EfCoreTicketIssueTypeRepository(IDbContextProvider<ITicketingDbContext> dbContextProvider)
        : base(dbContextProvider)
    {
    }

    public virtual async Task<TicketIssueType?> FindByProjectKeyAsync(Guid projectId, string key, CancellationToken cancellationToken = default)
    {
        var normalized = key.Trim().ToLowerInvariant();
        return await (await GetQueryableAsync())
            .FirstOrDefaultAsync(item => item.ProjectId == projectId && item.Key == normalized, GetCancellationToken(cancellationToken));
    }

    public virtual async Task<List<TicketIssueType>> GetListByProjectAsync(Guid projectId, CancellationToken cancellationToken = default)
    {
        return await (await GetQueryableAsync())
            .Where(item => item.ProjectId == projectId)
            .OrderBy(item => item.SortOrder)
            .ThenBy(item => item.Name)
            .ToListAsync(GetCancellationToken(cancellationToken));
    }
}
