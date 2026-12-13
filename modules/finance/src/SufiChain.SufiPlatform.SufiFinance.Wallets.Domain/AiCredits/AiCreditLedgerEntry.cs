using Volo.Abp.Domain.Entities;

namespace SufiChain.SufiPlatform.SufiFinance.Wallets;

/// <summary>
/// Append-only movement for an <see cref="AiCreditLedger"/>.
/// Stored in its own table and Mongo collection, queried by source key.
/// The ledger does not load this history.
/// </summary>
public class AiCreditLedgerEntry : Entity<Guid>
{
    public Guid LedgerId { get; private set; }

    public AiCreditLedgerMovement Movement { get; private set; }

    /// <summary>Credits added to or removed from the included bucket. Zero when this movement does not touch it.</summary>
    public decimal IncludedAmount { get; private set; }

    /// <summary>Credits added to or removed from the purchased bucket. Zero when this movement does not touch it.</summary>
    public decimal PurchasedAmount { get; private set; }

    public decimal IncludedBalanceAfter { get; private set; }

    public decimal PurchasedBalanceAfter { get; private set; }

    public string SourceKey { get; private set; } = string.Empty;

    /// <summary>Plan that this grant belongs to. Null for movements that are not plan grants.</summary>
    public Guid? PlanId { get; private set; }

    public DateTime? PeriodStart { get; private set; }

    public DateTime? PeriodEnd { get; private set; }

    public DateTime OccurredAt { get; private set; }

    protected AiCreditLedgerEntry()
    {
    }

    internal AiCreditLedgerEntry(
        Guid id,
        Guid ledgerId,
        AiCreditLedgerMovement movement,
        decimal includedAmount,
        decimal purchasedAmount,
        decimal includedBalanceAfter,
        decimal purchasedBalanceAfter,
        string sourceKey,
        Guid? planId,
        DateTime? periodStart,
        DateTime? periodEnd,
        DateTime occurredAt) : base(id)
    {
        LedgerId = ledgerId;
        Movement = movement;
        IncludedAmount = includedAmount;
        PurchasedAmount = purchasedAmount;
        IncludedBalanceAfter = includedBalanceAfter;
        PurchasedBalanceAfter = purchasedBalanceAfter;
        SourceKey = sourceKey;
        PlanId = planId;
        PeriodStart = periodStart;
        PeriodEnd = periodEnd;
        OccurredAt = occurredAt;
    }
}
