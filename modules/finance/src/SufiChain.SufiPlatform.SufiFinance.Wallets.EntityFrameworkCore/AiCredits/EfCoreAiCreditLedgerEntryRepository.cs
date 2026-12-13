using Microsoft.EntityFrameworkCore;
using SufiChain.SufiPlatform.SufiFinance.Wallets.EntityFrameworkCore;
using Volo.Abp.Domain.Repositories.EntityFrameworkCore;
using Volo.Abp.EntityFrameworkCore;

namespace SufiChain.SufiPlatform.SufiFinance.Wallets;

public class EfCoreAiCreditLedgerEntryRepository
    : EfCoreRepository<ISufiFinanceWalletsDbContext, AiCreditLedgerEntry, Guid>, IAiCreditLedgerEntryRepository
{
    public EfCoreAiCreditLedgerEntryRepository(IDbContextProvider<ISufiFinanceWalletsDbContext> dbContextProvider)
        : base(dbContextProvider)
    {
    }

    public virtual async Task<AiCreditLedgerEntry?> FindBySourceKeyAsync(
        Guid ledgerId,
        string sourceKey,
        CancellationToken cancellationToken = default)
    {
        return await (await GetQueryableAsync())
            .FirstOrDefaultAsync(
                entry => entry.LedgerId == ledgerId && entry.SourceKey == sourceKey,
                GetCancellationToken(cancellationToken));
    }

    public virtual async Task<List<AiCreditLedgerEntry>> GetListByLedgerAsync(
        Guid ledgerId,
        int maxCount,
        CancellationToken cancellationToken = default)
    {
        return await (await GetQueryableAsync())
            .Where(entry => entry.LedgerId == ledgerId)
            .OrderByDescending(entry => entry.OccurredAt)
            .ThenByDescending(entry => entry.Id)
            .Take(maxCount)
            .ToListAsync(GetCancellationToken(cancellationToken));
    }
}
