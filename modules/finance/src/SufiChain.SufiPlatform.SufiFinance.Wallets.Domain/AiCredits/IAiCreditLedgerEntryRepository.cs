using Volo.Abp.Domain.Repositories;

namespace SufiChain.SufiPlatform.SufiFinance.Wallets;

/// <summary>
/// Append-only AI Credit history, stored apart from <see cref="AiCreditLedger"/>.
/// <see cref="AiCreditLedgerManager"/> loads one row by source key and inserts a new entry
/// in the same unit of work as the ledger update.
/// </summary>
public interface IAiCreditLedgerEntryRepository : IRepository<AiCreditLedgerEntry, Guid>
{
    Task<AiCreditLedgerEntry?> FindBySourceKeyAsync(
        Guid ledgerId,
        string sourceKey,
        CancellationToken cancellationToken = default);

    Task<List<AiCreditLedgerEntry>> GetListByLedgerAsync(
        Guid ledgerId,
        int maxCount,
        CancellationToken cancellationToken = default);
}
