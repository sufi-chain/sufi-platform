using Volo.Abp.Domain.Repositories;

namespace SufiChain.SufiPlatform.SufiFinance.Wallets;

public interface IWalletRepository : IRepository<Wallet, Guid>
{
    Task<Wallet?> FindByOwnerAsync(Guid? tenantId, string ownerType, string ownerId, string currencyCode,
        bool includeDetails = true, CancellationToken cancellationToken = default);
    Task<Wallet?> FindByIdempotencyKeyAsync(string idempotencyKey, bool includeDetails = true,
        CancellationToken cancellationToken = default);
    Task<List<Wallet>> GetListAsync(string? ownerType, string? filter, string? currencyCode, WalletStatus? status,
        int skipCount, int maxResultCount, string? sorting, CancellationToken cancellationToken = default);
    Task<long> GetCountAsync(string? ownerType, string? filter, string? currencyCode, WalletStatus? status,
        CancellationToken cancellationToken = default);
    Task<List<Wallet>> GetExpiredReservationWalletsAsync(DateTime asOf, int maxResultCount,
        CancellationToken cancellationToken = default);
}
