using MongoDB.Driver.Linq;
using SufiChain.SufiPlatform.SufiFinance.Wallets.MongoDB;
using Volo.Abp.Domain.Repositories.MongoDB;
using Volo.Abp.MongoDB;

namespace SufiChain.SufiPlatform.SufiFinance.Wallets;

public class MongoAiCreditLedgerEntryRepository
    : MongoDbRepository<ISufiFinanceWalletsMongoDbContext, AiCreditLedgerEntry, Guid>, IAiCreditLedgerEntryRepository
{
    public MongoAiCreditLedgerEntryRepository(
        IMongoDbContextProvider<ISufiFinanceWalletsMongoDbContext> dbContextProvider)
        : base(dbContextProvider)
    {
    }

    public virtual async Task<AiCreditLedgerEntry?> FindBySourceKeyAsync(
        Guid ledgerId,
        string sourceKey,
        CancellationToken cancellationToken = default)
    {
        return await (await GetQueryableAsync(GetCancellationToken(cancellationToken)))
            .FirstOrDefaultAsync(
                entry => entry.LedgerId == ledgerId && entry.SourceKey == sourceKey,
                GetCancellationToken(cancellationToken));
    }

    public virtual async Task<List<AiCreditLedgerEntry>> GetListByLedgerAsync(
        Guid ledgerId,
        int maxCount,
        CancellationToken cancellationToken = default)
    {
        return await (await GetQueryableAsync(GetCancellationToken(cancellationToken)))
            .Where(entry => entry.LedgerId == ledgerId)
            .OrderByDescending(entry => entry.OccurredAt)
            .ThenByDescending(entry => entry.Id)
            .Take(maxCount)
            .ToListAsync(GetCancellationToken(cancellationToken));
    }
}
