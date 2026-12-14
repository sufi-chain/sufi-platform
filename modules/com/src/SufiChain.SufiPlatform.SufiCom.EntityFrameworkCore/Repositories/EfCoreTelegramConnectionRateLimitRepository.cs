using Microsoft.EntityFrameworkCore;
using SufiChain.SufiPlatform.SufiCom.Connections;
using Volo.Abp.Domain.Repositories.EntityFrameworkCore;
using Volo.Abp.EntityFrameworkCore;

namespace SufiChain.SufiPlatform.SufiCom.EntityFrameworkCore.Repositories;

public class EfCoreTelegramConnectionRateLimitRepository :
    EfCoreRepository<ISufiComDbContext, TelegramConnectionRateLimit, Guid>,
    ITelegramConnectionRateLimitRepository
{
    public EfCoreTelegramConnectionRateLimitRepository(IDbContextProvider<ISufiComDbContext> dbContextProvider)
        : base(dbContextProvider)
    {
    }

    public virtual async Task<TelegramConnectionRateLimit> GetOrCreateForDateAsync(
        Guid connectionId,
        DateTime date,
        CancellationToken cancellationToken = default)
    {
        var utcDate = DateTime.SpecifyKind(date.Date, DateTimeKind.Utc);
        var dbSet = await GetDbSetAsync();

        var existing = await dbSet.FirstOrDefaultAsync(
            x => x.ConnectionId == connectionId && x.Date == utcDate,
            GetCancellationToken(cancellationToken));

        if (existing != null)
        {
            return existing;
        }

        var row = new TelegramConnectionRateLimit(Guid.NewGuid(), CurrentTenant.Id, connectionId, utcDate);
        return await InsertAsync(row, autoSave: true, cancellationToken: GetCancellationToken(cancellationToken));
    }
}
