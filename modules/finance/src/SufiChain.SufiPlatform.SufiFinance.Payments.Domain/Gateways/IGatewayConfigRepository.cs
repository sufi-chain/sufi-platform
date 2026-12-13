using Volo.Abp.Domain.Repositories;

namespace SufiChain.SufiPlatform.SufiFinance.Payments;

public interface IGatewayConfigRepository : IRepository<GatewayConfig, Guid>
{
    Task<List<GatewayConfig>> GetCompatibleListAsync(
        string currencyCode,
        GatewayEnvironment? environment = null,
        CancellationToken cancellationToken = default);
    Task<List<GatewayConfig>> GetActiveByProviderAsync(
        string providerKey,
        CancellationToken cancellationToken = default);
}
