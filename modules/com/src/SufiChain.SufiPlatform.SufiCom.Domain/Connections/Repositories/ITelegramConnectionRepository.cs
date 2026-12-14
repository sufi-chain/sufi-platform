using Volo.Abp.Domain.Repositories;

namespace SufiChain.SufiPlatform.SufiCom.Connections;

public interface ITelegramConnectionRepository : IRepository<TelegramConnection, Guid>
{
    /// <summary>
    /// Returns all connections for the current tenant (ABP applies the tenant filter automatically).
    /// </summary>
    Task<List<TelegramConnection>> GetListByTenantAsync(
        Guid? tenantId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Returns the connection currently marked as the default outbound for the tenant, if any.
    /// </summary>
    Task<TelegramConnection?> GetDefaultOutboundAsync(
        Guid? tenantId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Looks up a connection by the ForeignHost session key (used to correlate callbacks).
    /// </summary>
    Task<TelegramConnection?> FindByForeignSessionKeyAsync(
        string foreignSessionKey,
        CancellationToken cancellationToken = default);
}
