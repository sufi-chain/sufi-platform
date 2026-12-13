using Volo.Abp.Domain.Services;
using Volo.Abp.Guids;
using Volo.Abp.Uow;

namespace SufiChain.SufiPlatform.SufiFinance.Wallets;

/// <summary>
/// Persists an <see cref="AiCreditLedger"/> change and its append-only entry together.
/// A new entry is inserted in the same unit of work as the ledger update.
/// A repeated source key loads the recorded entry and does not insert or update again.
/// Included-lot ids come from <see cref="IGuidGenerator"/>.
/// Pass <see cref="AiCreditNegativeGraceReader"/> into <see cref="DebitUsageAsync"/>; do not hard-code the grace default.
/// </summary>
public class AiCreditLedgerManager : DomainService
{
    private readonly IAiCreditLedgerRepository _ledgers;
    private readonly IAiCreditLedgerEntryRepository _entries;
    private readonly IGuidGenerator _guidGenerator;

    public AiCreditLedgerManager(
        IAiCreditLedgerRepository ledgers,
        IAiCreditLedgerEntryRepository entries,
        IGuidGenerator guidGenerator)
    {
        _ledgers = ledgers;
        _entries = entries;
        _guidGenerator = guidGenerator;
    }

    [UnitOfWork(true)]
    public virtual Task<AiCreditLedgerEntry> GrantIncludedAsync(
        Guid ledgerId,
        decimal amount,
        string sourceKey,
        DateTime occurredAt,
        Guid? planId = null,
        DateTime? periodStart = null,
        DateTime? periodEnd = null)
    {
        var entryId = _guidGenerator.Create();
        var lotId = _guidGenerator.Create();
        return SaveNewOrReplayAsync(ledgerId, sourceKey, (ledger, recorded) =>
            ledger.GrantIncluded(
                entryId,
                lotId,
                amount,
                sourceKey,
                occurredAt,
                recorded,
                planId,
                periodStart,
                periodEnd));
    }

    [UnitOfWork(true)]
    public virtual Task<AiCreditLedgerEntry> TopUpPurchasedAsync(
        Guid ledgerId,
        decimal amount,
        string sourceKey,
        DateTime occurredAt)
    {
        var entryId = _guidGenerator.Create();
        return SaveNewOrReplayAsync(ledgerId, sourceKey, (ledger, recorded) =>
            ledger.TopUpPurchased(entryId, amount, sourceKey, occurredAt, recorded));
    }

    [UnitOfWork(true)]
    public virtual Task<AiCreditLedgerEntry> DebitUsageAsync(
        Guid ledgerId,
        decimal amount,
        string sourceKey,
        DateTime occurredAt,
        decimal graceLimit)
    {
        var entryId = _guidGenerator.Create();
        return SaveNewOrReplayAsync(ledgerId, sourceKey, (ledger, recorded) =>
            ledger.DebitUsage(entryId, amount, sourceKey, occurredAt, graceLimit, recorded));
    }

    [UnitOfWork(true)]
    public virtual Task<AiCreditLedgerEntry> ExpireIncludedAsync(
        Guid ledgerId,
        string sourceKey,
        DateTime occurredAt,
        DateTime? periodStart,
        DateTime? periodEnd)
    {
        var entryId = _guidGenerator.Create();
        return SaveNewOrReplayAsync(ledgerId, sourceKey, (ledger, recorded) =>
            ledger.ExpireIncluded(entryId, sourceKey, occurredAt, periodStart, periodEnd, recorded));
    }

    private async Task<AiCreditLedgerEntry> SaveNewOrReplayAsync(
        Guid ledgerId,
        string sourceKey,
        Func<AiCreditLedger, AiCreditLedgerEntry?, AiCreditLedgerEntry> apply)
    {
        var ledger = await _ledgers.GetAsync(ledgerId);
        var recorded = await _entries.FindBySourceKeyAsync(ledger.Id, sourceKey);
        var entry = apply(ledger, recorded);
        if (recorded != null)
        {
            return entry;
        }

        await _ledgers.UpdateAsync(ledger);
        await _entries.InsertAsync(entry);
        return entry;
    }
}
