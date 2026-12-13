namespace SufiChain.SufiPlatform.SufiFinance.Accounting;

/// <summary>
/// Generic account classifications. Localized accounting presentations must
/// not add fixed hierarchy levels to this model.
/// </summary>
public enum AccountType
{
    Asset = 0,
    Liability = 1,
    Equity = 2,
    Revenue = 3,
    Expense = 4,
    OffBalance = 5
}
