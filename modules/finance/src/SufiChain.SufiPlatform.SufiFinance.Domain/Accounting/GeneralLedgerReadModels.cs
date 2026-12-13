namespace SufiChain.SufiPlatform.SufiFinance.Accounting;

/// <summary>
/// Read-only filter used by General Ledger queries.
/// </summary>
public sealed record GeneralLedgerQuery(
    Guid? ChartOfAccountsId = null,
    Guid? FiscalPeriodId = null,
    Guid? AccountId = null,
    DateTime? FromDate = null,
    DateTime? ToDate = null,
    string? CurrencyCode = null,
    string? BaseCurrencyCode = null,
    Guid? DimensionId = null,
    Guid? DimensionValueId = null);

/// <summary>
/// Aggregated posted amounts for one account and currency pair.
/// </summary>
public sealed record GeneralLedgerAccountBalance(
    Guid AccountId,
    Guid ChartOfAccountsId,
    string AccountCode,
    string AccountName,
    AccountType AccountType,
    string CurrencyCode,
    string BaseCurrencyCode,
    decimal DebitAmount,
    decimal CreditAmount,
    decimal BaseDebitAmount,
    decimal BaseCreditAmount)
{
    public decimal Balance => DebitAmount - CreditAmount;

    public decimal BaseBalance => BaseDebitAmount - BaseCreditAmount;
}

/// <summary>
/// A posted journal line with its source reference for audit tracing.
/// </summary>
public sealed record GeneralLedgerLine(
    Guid JournalEntryId,
    Guid JournalLineId,
    Guid AccountId,
    Guid ChartOfAccountsId,
    Guid JournalId,
    Guid FiscalPeriodId,
    string EntryNumber,
    DateTime EntryDate,
    DateTime PostedAt,
    string CurrencyCode,
    string BaseCurrencyCode,
    decimal DebitAmount,
    decimal CreditAmount,
    decimal BaseDebitAmount,
    decimal BaseCreditAmount,
    string SourceType,
    string SourceId,
    Guid? SourceEventId,
    string? Description);

/// <summary>
/// Aggregate totals for a General Ledger query.
/// </summary>
public sealed record GeneralLedgerTotals(
    decimal DebitAmount,
    decimal CreditAmount,
    decimal BaseDebitAmount,
    decimal BaseCreditAmount)
{
    public decimal Balance => DebitAmount - CreditAmount;

    public decimal BaseBalance => BaseDebitAmount - BaseCreditAmount;
}
