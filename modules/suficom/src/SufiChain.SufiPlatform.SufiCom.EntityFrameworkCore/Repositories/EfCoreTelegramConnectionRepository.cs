using Microsoft.EntityFrameworkCore;
using SufiChain.SufiPlatform.SufiCom.Connections;
using Volo.Abp.Domain.Repositories.EntityFrameworkCore;
using Volo.Abp.EntityFrameworkCore;

namespace SufiChain.SufiPlatform.SufiCom.EntityFrameworkCore.Repositories;

public class EfCoreTelegramConnectionRepository :
    EfCoreRepository<ISufiComDbContext, TelegramConnection, Guid>,
    ITelegramConnectionRepository
{
    public EfCoreTelegramConnectionRepository(IDbContextProvider<ISufiComDbContext> dbContextProvider)
        : base(dbContextProvider)
    {
    }

    public virtual async Task<List<TelegramConnection>> GetListByTenantAsync(
        Guid? tenantId,
        CancellationToken cancellationToken = default)
    {
        return await (await GetDbSetAsync())
            .Where(x => x.TenantId == tenantId)
            .OrderByDescending(x => x.CreationTime)
            .ToListAsync(GetCancellationToken(cancellationToken));
    }

    public virtual async Task<TelegramConnection?> GetDefaultOutboundAsync(
        Guid? tenantId,
        CancellationToken cancellationToken = default)
    {
        return await (await GetDbSetAsync())
            .FirstOrDefaultAsync(
                x => x.TenantId == tenantId && x.IsDefaultOutbound,
                GetCancellationToken(cancellationToken));
    }

    public virtual async Task<TelegramConnection?> FindByForeignSessionKeyAsync(
        string foreignSessionKey,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(foreignSessionKey))
        {
            return null;
        }

        return await (await GetDbSetAsync())
            .FirstOrDefaultAsync(
                x => x.ForeignSessionKey == foreignSessionKey,
                GetCancellationToken(cancellationToken));
    }
}
