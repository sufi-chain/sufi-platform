using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using SufiChain.SufiPlatform.SufiCom.EntityFrameworkCore;
using SufiChain.SufiPlatform.SufiCom.Communication;
using SufiChain.SufiPlatform.SufiCom.Communication.Entities;
using SufiChain.SufiPlatform.SufiCom.Communication.Repositories;
using SufiChain.SufiPlatform.SufiCom.Notifications;
using Volo.Abp.Domain.Repositories.EntityFrameworkCore;
using Volo.Abp.EntityFrameworkCore;
using Volo.Abp.Guids;

namespace SufiChain.SufiPlatform.SufiCom.EntityFrameworkCore.Repositories;

public class EfCoreChannelMessageStatsDailyRepository :
    EfCoreRepository<ISufiComDbContext, ChannelMessageStatsDaily, Guid>,
    IChannelMessageStatsDailyRepository
{
    protected new IGuidGenerator GuidGenerator { get; }

    public EfCoreChannelMessageStatsDailyRepository(
        IDbContextProvider<ISufiComDbContext> dbContextProvider,
        IGuidGenerator guidGenerator)
        : base(dbContextProvider)
    {
        GuidGenerator = guidGenerator;
    }

    public virtual async Task IncrementAsync(
        Guid? tenantId,
        DateTime statDate,
        NotificationChannels channel,
        ChannelMessageStatsDelta delta,
        CancellationToken cancellationToken = default)
    {
        var normalizedDate = statDate.Date;
        var bucket = await (await GetDbSetAsync())
            .FirstOrDefaultAsync(
                x => x.TenantId == tenantId && x.StatDate == normalizedDate && x.Channel == channel,
                GetCancellationToken(cancellationToken));

        if (bucket == null)
        {
            bucket = new ChannelMessageStatsDaily(GuidGenerator.Create(), tenantId, normalizedDate, channel);
            bucket.Increment(delta);
            await InsertAsync(bucket, autoSave: true, cancellationToken: cancellationToken);
            return;
        }

        bucket.Increment(delta);
        await UpdateAsync(bucket, autoSave: true, cancellationToken: cancellationToken);
    }

    public virtual async Task<List<ChannelMessageStatsSummary>> SumByChannelAsync(
        Guid? tenantId,
        DateTime? startDate,
        DateTime? endDate,
        CancellationToken cancellationToken = default)
    {
        var query = (await GetDbSetAsync()).AsQueryable();

        if (tenantId.HasValue)
        {
            query = query.Where(x => x.TenantId == tenantId);
        }

        if (startDate.HasValue)
        {
            query = query.Where(x => x.StatDate >= startDate.Value.Date);
        }

        if (endDate.HasValue)
        {
            query = query.Where(x => x.StatDate < endDate.Value.Date);
        }

        return await query
            .GroupBy(x => x.Channel)
            .Select(g => new ChannelMessageStatsSummary
            {
                Channel = g.Key,
                SentCount = g.Sum(x => x.SentCount),
                DeliveredCount = g.Sum(x => x.DeliveredCount),
                FailedCount = g.Sum(x => x.FailedCount),
                SkippedCount = g.Sum(x => x.SkippedCount)
            })
            .ToListAsync(GetCancellationToken(cancellationToken));
    }
}
