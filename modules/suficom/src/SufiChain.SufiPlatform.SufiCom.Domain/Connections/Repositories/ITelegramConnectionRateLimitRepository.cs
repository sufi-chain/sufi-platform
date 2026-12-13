using Volo.Abp.Domain.Repositories;

namespace SufiChain.SufiPlatform.SufiCom.Connections;

public interface ITelegramConnectionRateLimitRepository : IRepository<TelegramConnectionRateLimit, Guid>
{
    /// <summary>
    /// Returns the counter row for <paramref name="connectionId"/> on <paramref name="date"/>,
    /// creating it if missing. Idempotent. Implementations must apply the current tenant filter.
    /// </summary>
    Task<TelegramConnectionRateLimit> GetOrCreateForDateAsync(
        Guid connectionId,
        DateTime date,
        CancellationToken cancellationToken = default);
}
