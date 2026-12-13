using Microsoft.EntityFrameworkCore;
using SufiChain.SufiPlatform.SufiFinance.Payments.EntityFrameworkCore;
using Volo.Abp.Domain.Repositories.EntityFrameworkCore;
using Volo.Abp.EntityFrameworkCore;

namespace SufiChain.SufiPlatform.SufiFinance.Payments;

public class EfCoreGatewayConfigRepository
    : EfCoreRepository<ISufiFinancePaymentsDbContext, GatewayConfig, Guid>, IGatewayConfigRepository
{
    public EfCoreGatewayConfigRepository(
        IDbContextProvider<ISufiFinancePaymentsDbContext> dbContextProvider)
        : base(dbContextProvider)
    {
    }

    public virtual async Task<List<GatewayConfig>> GetCompatibleListAsync(
        string currencyCode,
        GatewayEnvironment? environment = null,
        CancellationToken cancellationToken = default)
    {
        var normalizedCurrencyCode = currencyCode.Trim().ToUpperInvariant();
        var query = (await GetQueryableAsync())
            .Where(gateway => gateway.IsActive)
            .WhereIf(environment.HasValue, gateway => gateway.Environment == environment);

        var candidates = await query
            .OrderBy(gateway => gateway.SortOrder)
            .ThenBy(gateway => gateway.Name)
            .ToListAsync(GetCancellationToken(cancellationToken));

        return candidates.Where(gateway => gateway.SupportsCurrency(normalizedCurrencyCode)).ToList();
    }

    public virtual async Task<List<GatewayConfig>> GetActiveByProviderAsync(
        string providerKey,
        CancellationToken cancellationToken = default)
    {
        return await (await GetQueryableAsync())
            .Where(gateway => gateway.IsActive && gateway.ProviderKey == providerKey)
            .OrderBy(gateway => gateway.SortOrder)
            .ThenBy(gateway => gateway.Name)
            .ToListAsync(GetCancellationToken(cancellationToken));
    }
}
