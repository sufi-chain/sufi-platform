using SufiChain.SufiPlatform.SufiFinance.Currencies;
using Volo.Abp;
using Volo.Abp.Domain.Entities.Auditing;
using Volo.Abp.MultiTenancy;

namespace SufiChain.SufiPlatform.SufiFinance.Wallets;

/// <summary>
/// Host-scoped AI Credit ledger for one tenant.
/// The row is stored with <see cref="TenantId"/> null so it lives in the host database.
/// <see cref="SubjectTenantId"/> is the tenant the balance belongs to.
/// Included credits are the plan's monthly grant and can expire. Purchased credits carry over.
/// Each open included period is an <see cref="AiCreditIncludedLot"/>. Usage draws the lot that expires soonest.
/// Expiry removes only the lot for the period it closes.
/// Append-only entries are not stored on this aggregate. The caller loads one entry by source key
/// and passes it as <c>recordedEntry</c>. A null recorded entry means that key is new.
/// <see cref="AiCreditLedgerManager"/> inserts that new entry in the same unit of work as the ledger update.
/// A new included lot takes its id from <see cref="Volo.Abp.Guids.IGuidGenerator"/>.
/// Amounts are AIC: one credit equals one USD, two decimal places, half away from zero.
/// A credit is a non-refundable usage allowance. It is not cash.
/// Selling, purchase, and plan-grant flows are outside this aggregate.
/// </summary>
public class AiCreditLedger : FullAuditedAggregateRoot<Guid>, IMultiTenant
{
    private readonly List<AiCreditIncludedLot> _includedLots = [];

    /// <summary>Always null. The ledger is host-scoped, not a tenant-database row.</summary>
    public Guid? TenantId { get; private set; }

    public Guid SubjectTenantId { get; private set; }

    /// <summary>Plan whose included grant is current. Null until a grant names a plan.</summary>
    public Guid? PlanId { get; private set; }

    public decimal IncludedBalance { get; private set; }

    public decimal PurchasedBalance { get; private set; }

    public DateTime? IncludedPeriodStart { get; private set; }

    public DateTime? IncludedPeriodEnd { get; private set; }

    public IReadOnlyCollection<AiCreditIncludedLot> IncludedLots => _includedLots.AsReadOnly();

    protected AiCreditLedger()
    {
    }

    public AiCreditLedger(Guid id, Guid subjectTenantId) : base(id)
    {
        if (subjectTenantId == Guid.Empty)
        {
            throw new BusinessException(SufiFinanceWalletsErrorCodes.AiCreditTenantRequired);
        }

        SubjectTenantId = subjectTenantId;
        TenantId = null;
    }

    /// <summary>
    /// Host callers pass a null tenant id and may read any ledger.
    /// A tenant caller may read only the ledger whose subject is that tenant.
    /// </summary>
    public AiCreditBalance ReadBalance(Guid? callerTenantId)
    {
        if (callerTenantId.HasValue && callerTenantId.Value != SubjectTenantId)
        {
            throw new BusinessException(SufiFinanceWalletsErrorCodes.AiCreditLedgerNotReadable);
        }

        return new AiCreditBalance(IncludedBalance, PurchasedBalance);
    }

    /// <summary>
    /// Grants included credits. <paramref name="newLotId"/> is the id of a lot this grant opens.
    /// It comes from <see cref="Volo.Abp.Guids.IGuidGenerator"/> and is ignored when that period already has a lot.
    /// </summary>
    public AiCreditLedgerEntry GrantIncluded(
        Guid entryId,
        Guid newLotId,
        decimal amount,
        string sourceKey,
        DateTime occurredAt,
        AiCreditLedgerEntry? recordedEntry,
        Guid? planId = null,
        DateTime? periodStart = null,
        DateTime? periodEnd = null)
    {
        var rounded = NormalizePositive(amount);
        var key = NormalizeKey(sourceKey);
        planId = NormalizePlan(planId);
        EnsurePeriod(periodStart, periodEnd);
        recordedEntry = AcceptRecorded(recordedEntry, key);

        if (recordedEntry != null)
        {
            EnsureSame(
                recordedEntry,
                AiCreditLedgerMovement.Grant,
                rounded,
                purchasedAmount: 0m,
                planId,
                periodStart,
                periodEnd);
            return recordedEntry;
        }

        AddIncluded(newLotId, rounded, planId, periodStart, periodEnd);
        RememberPlan(planId, periodStart, periodEnd);
        return Append(
            entryId,
            AiCreditLedgerMovement.Grant,
            rounded,
            purchasedAmount: 0m,
            key,
            planId,
            periodStart,
            periodEnd,
            occurredAt);
    }

    public AiCreditLedgerEntry TopUpPurchased(
        Guid entryId,
        decimal amount,
        string sourceKey,
        DateTime occurredAt,
        AiCreditLedgerEntry? recordedEntry)
    {
        var rounded = NormalizePositive(amount);
        var key = NormalizeKey(sourceKey);
        recordedEntry = AcceptRecorded(recordedEntry, key);
        if (recordedEntry != null)
        {
            EnsureSame(
                recordedEntry,
                AiCreditLedgerMovement.TopUp,
                includedAmount: 0m,
                rounded,
                planId: null,
                periodStart: null,
                periodEnd: null);
            return recordedEntry;
        }

        PurchasedBalance = AiCreditUnit.Round(PurchasedBalance + rounded);
        return Append(
            entryId,
            AiCreditLedgerMovement.TopUp,
            includedAmount: 0m,
            rounded,
            key,
            planId: null,
            periodStart: null,
            periodEnd: null,
            occurredAt);
    }

    /// <summary>
    /// Debits usage from the positive included balance first, then the purchased balance.
    /// Included credits are drawn from the lot that expires soonest.
    /// Purchased credits may go negative down to <paramref name="graceLimit"/>.
    /// The same source key returns <paramref name="recordedEntry"/> and does not debit again.
    /// </summary>
    public AiCreditLedgerEntry DebitUsage(
        Guid entryId,
        decimal amount,
        string sourceKey,
        DateTime occurredAt,
        decimal graceLimit,
        AiCreditLedgerEntry? recordedEntry)
    {
        var rounded = NormalizePositive(amount);
        var roundedGrace = NormalizeGrace(graceLimit);
        var key = NormalizeKey(sourceKey);
        recordedEntry = AcceptRecorded(recordedEntry, key);
        if (recordedEntry != null)
        {
            if (recordedEntry.Movement != AiCreditLedgerMovement.UsageDebit
                || AiCreditUnit.Round(recordedEntry.IncludedAmount + recordedEntry.PurchasedAmount) != rounded)
            {
                throw new BusinessException(SufiFinanceWalletsErrorCodes.IdempotencyConflict);
            }

            return recordedEntry;
        }

        var projected = AiCreditUnit.Round(IncludedBalance + PurchasedBalance - rounded);
        if (projected < AiCreditUnit.Round(-roundedGrace))
        {
            throw new BusinessException(SufiFinanceWalletsErrorCodes.InsufficientAvailableBalance);
        }

        var positiveIncluded = IncludedBalance > 0m ? IncludedBalance : 0m;
        var fromIncluded = Math.Min(positiveIncluded, rounded);
        var fromPurchased = AiCreditUnit.Round(rounded - fromIncluded);
        DrawIncluded(fromIncluded);
        PurchasedBalance = AiCreditUnit.Round(PurchasedBalance - fromPurchased);
        return Append(
            entryId,
            AiCreditLedgerMovement.UsageDebit,
            fromIncluded,
            fromPurchased,
            key,
            planId: null,
            periodStart: null,
            periodEnd: null,
            occurredAt);
    }

    /// <summary>
    /// Removes the included lot for <paramref name="periodStart"/> and <paramref name="periodEnd"/>.
    /// A newer grant, and a negative purchased balance, stay in place.
    /// Both period values null closes the unscoped included lot.
    /// A repeated source key returns <paramref name="recordedEntry"/>.
    /// </summary>
    public AiCreditLedgerEntry ExpireIncluded(
        Guid entryId,
        string sourceKey,
        DateTime occurredAt,
        DateTime? periodStart,
        DateTime? periodEnd,
        AiCreditLedgerEntry? recordedEntry)
    {
        var key = NormalizeKey(sourceKey);
        EnsurePeriod(periodStart, periodEnd);
        recordedEntry = AcceptRecorded(recordedEntry, key);
        if (recordedEntry != null)
        {
            if (recordedEntry.Movement != AiCreditLedgerMovement.Expiry
                || recordedEntry.PurchasedAmount != 0m
                || recordedEntry.PlanId != null
                || recordedEntry.PeriodStart != periodStart
                || recordedEntry.PeriodEnd != periodEnd)
            {
                throw new BusinessException(SufiFinanceWalletsErrorCodes.IdempotencyConflict);
            }

            return recordedEntry;
        }

        var removed = RemoveIncludedLot(periodStart, periodEnd);
        return Append(
            entryId,
            AiCreditLedgerMovement.Expiry,
            removed,
            purchasedAmount: 0m,
            key,
            planId: null,
            periodStart,
            periodEnd,
            occurredAt);
    }

    private void AddIncluded(Guid newLotId, decimal amount, Guid? planId, DateTime? periodStart, DateTime? periodEnd)
    {
        var lot = FindLot(periodStart, periodEnd);
        if (lot == null)
        {
            if (newLotId == Guid.Empty)
            {
                throw new BusinessException(SufiFinanceWalletsErrorCodes.InvalidAmount);
            }

            lot = new AiCreditIncludedLot(newLotId, Id, planId, periodStart, periodEnd, 0m);
            _includedLots.Add(lot);
        }

        lot.Add(amount, planId);
        RecalculateIncluded();
    }

    private void DrawIncluded(decimal amount)
    {
        if (amount == 0m)
        {
            return;
        }

        var available = AiCreditUnit.Round(_includedLots.Sum(lot => lot.Remaining));
        if (available < amount)
        {
            throw new BusinessException(SufiFinanceWalletsErrorCodes.InsufficientAvailableBalance);
        }

        var left = amount;
        foreach (var lot in IncludedLotsInConsumeOrder())
        {
            if (left <= 0m)
            {
                break;
            }

            left = AiCreditUnit.Round(left - lot.Draw(left));
        }

        _includedLots.RemoveAll(lot => lot.Remaining <= 0m);
        RecalculateIncluded();
    }

    private decimal RemoveIncludedLot(DateTime? periodStart, DateTime? periodEnd)
    {
        var lot = FindLot(periodStart, periodEnd);
        if (lot == null || lot.Remaining <= 0m)
        {
            return 0m;
        }

        var removed = lot.Remaining;
        _includedLots.Remove(lot);
        RecalculateIncluded();
        return removed;
    }

    private void RecalculateIncluded()
    {
        IncludedBalance = AiCreditUnit.Round(_includedLots.Sum(lot => lot.Remaining));
    }

    private AiCreditIncludedLot? FindLot(DateTime? periodStart, DateTime? periodEnd) =>
        _includedLots.FirstOrDefault(lot => lot.PeriodStart == periodStart && lot.PeriodEnd == periodEnd);

    /// <summary>Lots with an end date are drawn first, soonest end first. An unscoped lot is last.</summary>
    private List<AiCreditIncludedLot> IncludedLotsInConsumeOrder() =>
        _includedLots
            .OrderBy(lot => lot.PeriodEnd.HasValue ? 0 : 1)
            .ThenBy(lot => lot.PeriodEnd)
            .ThenBy(lot => lot.PeriodStart.HasValue ? 0 : 1)
            .ThenBy(lot => lot.PeriodStart)
            .ToList();

    private AiCreditLedgerEntry Append(
        Guid entryId,
        AiCreditLedgerMovement movement,
        decimal includedAmount,
        decimal purchasedAmount,
        string sourceKey,
        Guid? planId,
        DateTime? periodStart,
        DateTime? periodEnd,
        DateTime occurredAt)
    {
        return new AiCreditLedgerEntry(
            entryId,
            Id,
            movement,
            includedAmount,
            purchasedAmount,
            IncludedBalance,
            PurchasedBalance,
            sourceKey,
            planId,
            periodStart,
            periodEnd,
            occurredAt);
    }

    private void RememberPlan(Guid? planId, DateTime? periodStart, DateTime? periodEnd)
    {
        if (planId.HasValue)
        {
            PlanId = planId;
        }

        if (periodStart.HasValue && periodEnd.HasValue)
        {
            IncludedPeriodStart = periodStart;
            IncludedPeriodEnd = periodEnd;
        }
    }

    private AiCreditLedgerEntry? AcceptRecorded(AiCreditLedgerEntry? recordedEntry, string sourceKey)
    {
        if (recordedEntry == null)
        {
            return null;
        }

        if (recordedEntry.LedgerId != Id
            || !string.Equals(recordedEntry.SourceKey, sourceKey, StringComparison.Ordinal))
        {
            throw new BusinessException(SufiFinanceWalletsErrorCodes.IdempotencyConflict);
        }

        return recordedEntry;
    }

    private static void EnsureSame(
        AiCreditLedgerEntry existing,
        AiCreditLedgerMovement movement,
        decimal includedAmount,
        decimal purchasedAmount,
        Guid? planId,
        DateTime? periodStart,
        DateTime? periodEnd)
    {
        if (existing.Movement != movement
            || existing.IncludedAmount != includedAmount
            || existing.PurchasedAmount != purchasedAmount
            || existing.PlanId != planId
            || existing.PeriodStart != periodStart
            || existing.PeriodEnd != periodEnd)
        {
            throw new BusinessException(SufiFinanceWalletsErrorCodes.IdempotencyConflict);
        }
    }

    private static decimal NormalizeGrace(decimal graceLimit)
    {
        if (graceLimit < 0)
        {
            throw new BusinessException(SufiFinanceWalletsErrorCodes.InvalidAmount);
        }

        return AiCreditUnit.Round(graceLimit);
    }

    private static decimal NormalizePositive(decimal amount)
    {
        var rounded = AiCreditUnit.Round(amount);
        if (rounded <= 0)
        {
            throw new BusinessException(SufiFinanceWalletsErrorCodes.InvalidAmount);
        }

        return rounded;
    }

    private static string NormalizeKey(string sourceKey) =>
        Check.NotNullOrWhiteSpace(sourceKey, nameof(sourceKey), SufiFinanceWalletsConsts.IdempotencyKeyLength);

    private static Guid? NormalizePlan(Guid? planId)
    {
        if (planId == Guid.Empty)
        {
            throw new BusinessException(SufiFinanceWalletsErrorCodes.AiCreditPlanInvalid);
        }

        return planId;
    }

    private static void EnsurePeriod(DateTime? periodStart, DateTime? periodEnd)
    {
        if (periodStart.HasValue != periodEnd.HasValue || (periodStart.HasValue && periodEnd <= periodStart))
        {
            throw new BusinessException(SufiFinanceWalletsErrorCodes.AiCreditInvalidPeriod);
        }
    }
}
