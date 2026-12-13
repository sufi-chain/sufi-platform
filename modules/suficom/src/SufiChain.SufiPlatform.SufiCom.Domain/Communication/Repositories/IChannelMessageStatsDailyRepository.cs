using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using SufiChain.SufiPlatform.SufiCom.Notifications;
using Volo.Abp.Domain.Repositories;

namespace SufiChain.SufiPlatform.SufiCom.Communication.Repositories;

/// <summary>
/// Repository for daily channel message statistics buckets.
/// </summary>
public interface IChannelMessageStatsDailyRepository : IRepository<Entities.ChannelMessageStatsDaily, Guid>
{
    Task IncrementAsync(
        Guid? tenantId,
        DateTime statDate,
        NotificationChannels channel,
        ChannelMessageStatsDelta delta,
        CancellationToken cancellationToken = default);

    Task<List<ChannelMessageStatsSummary>> SumByChannelAsync(
        Guid? tenantId,
        DateTime? startDate,
        DateTime? endDate,
        CancellationToken cancellationToken = default);
}
