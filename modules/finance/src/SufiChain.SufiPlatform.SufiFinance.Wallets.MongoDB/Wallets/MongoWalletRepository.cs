using MongoDB.Driver.Linq;
using SufiChain.SufiPlatform.SufiFinance.Wallets.MongoDB;
using Volo.Abp.Domain.Repositories.MongoDB;
using Volo.Abp.MongoDB;

namespace SufiChain.SufiPlatform.SufiFinance.Wallets;

public class MongoWalletRepository
    : MongoDbRepository<ISufiFinanceWalletsMongoDbContext, Wallet, Guid>, IWalletRepository
{
    public MongoWalletRepository(
        IMongoDbContextProvider<ISufiFinanceWalletsMongoDbContext> dbContextProvider)
        : base(dbContextProvider)
    {
    }

    public virtual async Task<Wallet?> FindByOwnerAsync(
        Guid? tenantId,
        string ownerType,
        string ownerId,
        string currencyCode,
        bool includeDetails = true,
        CancellationToken cancellationToken = default)
    {
        return await (await GetQueryableAsync(GetCancellationToken(cancellationToken)))
            .FirstOrDefaultAsync(
                wallet =>
                    wallet.TenantId == tenantId &&
                    wallet.OwnerType == ownerType &&
                    wallet.OwnerId == ownerId &&
                    wallet.CurrencyCode == currencyCode,
                GetCancellationToken(cancellationToken));
    }

    public virtual async Task<Wallet?> FindByIdempotencyKeyAsync(
        string idempotencyKey,
        bool includeDetails = true,
        CancellationToken cancellationToken = default)
    {
        return await (await GetQueryableAsync(GetCancellationToken(cancellationToken)))
            .FirstOrDefaultAsync(
                wallet =>
                    wallet.Entries.Any(entry => entry.IdempotencyKey == idempotencyKey) ||
                    wallet.Reservations.Any(reservation => reservation.IdempotencyKey == idempotencyKey),
                GetCancellationToken(cancellationToken));
    }

    public virtual async Task<List<Wallet>> GetListAsync(
        string? ownerType,
        string? filter,
        string? currencyCode,
        WalletStatus? status,
        int skipCount,
        int maxResultCount,
        string? sorting,
        CancellationToken cancellationToken = default)
    {
        var queryable = ApplyFilters(
            await GetQueryableAsync(GetCancellationToken(cancellationToken)),
            ownerType,
            filter,
            currencyCode,
            status);

        queryable = string.Equals(sorting, "balance", StringComparison.OrdinalIgnoreCase)
            ? queryable.OrderBy(wallet => wallet.Balance)
            : string.Equals(sorting, "balance desc", StringComparison.OrdinalIgnoreCase)
                ? queryable.OrderByDescending(wallet => wallet.Balance)
                : queryable.OrderByDescending(wallet => wallet.CreationTime);

        return await queryable
            .Skip(skipCount)
            .Take(maxResultCount)
            .ToListAsync(GetCancellationToken(cancellationToken));
    }

    public virtual async Task<long> GetCountAsync(
        string? ownerType,
        string? filter,
        string? currencyCode,
        WalletStatus? status,
        CancellationToken cancellationToken = default)
    {
        return await ApplyFilters(
                await GetQueryableAsync(GetCancellationToken(cancellationToken)),
                ownerType,
                filter,
                currencyCode,
                status)
            .LongCountAsync(GetCancellationToken(cancellationToken));
    }

    public virtual async Task<List<Wallet>> GetExpiredReservationWalletsAsync(
        DateTime asOf,
        int maxResultCount,
        CancellationToken cancellationToken = default)
    {
        return await (await GetQueryableAsync(GetCancellationToken(cancellationToken)))
            .Where(wallet => wallet.Reservations.Any(reservation =>
                reservation.Status == FundReservationStatus.Active &&
                reservation.ExpiresAt != null &&
                reservation.ExpiresAt <= asOf))
            .OrderBy(wallet => wallet.Id)
            .Take(maxResultCount)
            .ToListAsync(GetCancellationToken(cancellationToken));
    }

    protected virtual IQueryable<Wallet> ApplyFilters(
        IQueryable<Wallet> queryable,
        string? ownerType,
        string? filter,
        string? currencyCode,
        WalletStatus? status)
    {
        return queryable
            .WhereIf(!string.IsNullOrWhiteSpace(ownerType), wallet => wallet.OwnerType == ownerType)
            .WhereIf(
                !string.IsNullOrWhiteSpace(filter),
                wallet => wallet.OwnerId.Contains(filter!) || wallet.OwnerType.Contains(filter!))
            .WhereIf(!string.IsNullOrWhiteSpace(currencyCode), wallet => wallet.CurrencyCode == currencyCode)
            .WhereIf(status.HasValue, wallet => wallet.Status == status);
    }
}
