using System;
using System.Threading;
using System.Threading.Tasks;
using Volo.Abp.Domain.Repositories;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Usage;

public interface IChatUsageCounterRepository : IRepository<ChatUsageCounter, Guid>
{
    Task<long> GetCountAsync(
        Guid? tenantId,
        string counterKey,
        ChatUsageCounterPeriod period,
        DateTime periodStart,
        CancellationToken cancellationToken = default);

    Task<long> GetTokenCountAsync(
        Guid? tenantId,
        string counterKey,
        ChatUsageCounterPeriod period,
        DateTime periodStart,
        CancellationToken cancellationToken = default);

    Task IncrementAsync(
        Guid? tenantId,
        string counterKey,
        ChatUsageCounterPeriod period,
        DateTime periodStart,
        DateTime periodEnd,
        long count = 1,
        long tokenCount = 0,
        CancellationToken cancellationToken = default,
        bool joinAmbientUnitOfWork = false);

    /// <summary>
    /// Inserts one charge row for an assistant part. A second insert of the same key does not add another.
    /// </summary>
    Task<bool> InsertChargeAsync(
        Guid? tenantId,
        string chargeKey,
        CancellationToken cancellationToken = default);
}
