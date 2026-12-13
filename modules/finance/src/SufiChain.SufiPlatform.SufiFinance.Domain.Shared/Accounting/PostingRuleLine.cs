namespace SufiChain.SufiPlatform.SufiFinance.Accounting;

/// <summary>
/// A configured account target for a posting rule.
/// </summary>
public sealed record PostingRuleLine(
    Guid AccountId,
    PostingRuleSide Side,
    decimal AmountMultiplier = 1m);
