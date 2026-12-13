using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using SufiChain.SufiPlatform.SufiCom.EntityFrameworkCore;
using SufiChain.SufiPlatform.SufiCom.Communication;
using SufiChain.SufiPlatform.SufiCom.Communication.Entities;
using SufiChain.SufiPlatform.SufiCom.Communication.Repositories;
using Volo.Abp.Domain.Repositories.EntityFrameworkCore;
using Volo.Abp.EntityFrameworkCore;

namespace SufiChain.SufiPlatform.SufiCom.EntityFrameworkCore.Repositories;

public class EfCoreChannelMessageAuditRepository :
    EfCoreRepository<ISufiComDbContext, ChannelMessageAudit, Guid>,
    IChannelMessageAuditRepository
{
    public EfCoreChannelMessageAuditRepository(IDbContextProvider<ISufiComDbContext> dbContextProvider)
        : base(dbContextProvider)
    {
    }

    public virtual async Task<int> DeleteOlderThanAsync(
        DateTime olderThan,
        int batchSize = ChannelMessageAuditConsts.DefaultCleanupBatchSize,
        CancellationToken cancellationToken = default)
    {
        var totalDeleted = 0;

        while (true)
        {
            var dbContext = await GetDbContextAsync();
            var ids = await dbContext.Set<ChannelMessageAudit>()
                .Where(x => x.CreationTime < olderThan)
                .OrderBy(x => x.CreationTime)
                .Select(x => x.Id)
                .Take(batchSize)
                .ToListAsync(GetCancellationToken(cancellationToken));

            if (ids.Count == 0)
            {
                break;
            }

            var deleted = await dbContext.Set<ChannelMessageAudit>()
                .Where(x => ids.Contains(x.Id))
                .ExecuteDeleteAsync(GetCancellationToken(cancellationToken));

            totalDeleted += deleted;

            if (ids.Count < batchSize)
            {
                break;
            }
        }

        return totalDeleted;
    }
}
