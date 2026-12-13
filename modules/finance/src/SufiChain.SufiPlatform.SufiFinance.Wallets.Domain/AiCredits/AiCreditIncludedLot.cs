using SufiChain.SufiPlatform.SufiFinance.Currencies;
using Volo.Abp.Domain.Entities;

namespace SufiChain.SufiPlatform.SufiFinance.Wallets;

/// <summary>
/// Remaining included credits for one grant period on an <see cref="AiCreditLedger"/>.
/// Usage draws the lot that expires soonest. Expiry removes only that lot.
/// Open lots stay on the ledger. Append-only history does not.
/// </summary>
public class AiCreditIncludedLot : Entity<Guid>
{
    public Guid LedgerId { get; private set; }

    public Guid? PlanId { get; private set; }

    public DateTime? PeriodStart { get; private set; }

    public DateTime? PeriodEnd { get; private set; }

    public decimal Remaining { get; private set; }

    protected AiCreditIncludedLot()
    {
    }

    internal AiCreditIncludedLot(
        Guid id,
        Guid ledgerId,
        Guid? planId,
        DateTime? periodStart,
        DateTime? periodEnd,
        decimal remaining) : base(id)
    {
        LedgerId = ledgerId;
        PlanId = planId;
        PeriodStart = periodStart;
        PeriodEnd = periodEnd;
        Remaining = remaining;
    }

    internal void Add(decimal amount, Guid? planId)
    {
        Remaining = AiCreditUnit.Round(Remaining + amount);
        if (planId.HasValue)
        {
            PlanId = planId;
        }
    }

    internal decimal Draw(decimal amount)
    {
        var taken = Math.Min(Remaining, amount);
        Remaining = AiCreditUnit.Round(Remaining - taken);
        return taken;
    }
}
