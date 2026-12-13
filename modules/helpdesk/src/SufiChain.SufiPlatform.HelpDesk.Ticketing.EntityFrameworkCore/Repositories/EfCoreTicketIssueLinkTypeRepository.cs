using Microsoft.EntityFrameworkCore;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.EntityFrameworkCore;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Links;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Repositories;
using Volo.Abp.Domain.Repositories.EntityFrameworkCore;
using Volo.Abp.EntityFrameworkCore;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.EntityFrameworkCore.Repositories;

public class EfCoreTicketIssueLinkTypeRepository :
    EfCoreRepository<ITicketingDbContext, TicketIssueLinkType, Guid>,
    ITicketIssueLinkTypeRepository
{
    public EfCoreTicketIssueLinkTypeRepository(IDbContextProvider<ITicketingDbContext> dbContextProvider)
        : base(dbContextProvider)
    {
    }

    public virtual async Task<TicketIssueLinkType?> FindByKeyAsync(string key, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(key))
        {
            return null;
        }

        var normalized = key.Trim().ToLowerInvariant();
        var query = await GetQueryableAsync();
        return await query.FirstOrDefaultAsync(type => type.Key == normalized, GetCancellationToken(cancellationToken));
    }

    public virtual async Task<List<TicketIssueLinkType>> GetListOrderedAsync(CancellationToken cancellationToken = default)
    {
        var query = await GetQueryableAsync();
        return await query
            .OrderBy(type => type.IsSystem ? 0 : 1)
            .ThenBy(type => type.Key)
            .ToListAsync(GetCancellationToken(cancellationToken));
    }
}
