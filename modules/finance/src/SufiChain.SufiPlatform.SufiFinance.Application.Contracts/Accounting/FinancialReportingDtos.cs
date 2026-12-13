namespace SufiChain.SufiPlatform.SufiFinance.Accounting;

public sealed class FinancialStatementLineDto
{
    public Guid AccountId { get; set; }
    public Guid ChartOfAccountsId { get; set; }
    public string AccountCode { get; set; } = string.Empty;
    public string AccountName { get; set; } = string.Empty;
    public AccountType AccountType { get; set; }
    public string CurrencyCode { get; set; } = string.Empty;
    public string BaseCurrencyCode { get; set; } = string.Empty;
    public decimal DebitAmount { get; set; }
    public decimal CreditAmount { get; set; }
    public decimal Balance { get; set; }
    public decimal BaseDebitAmount { get; set; }
    public decimal BaseCreditAmount { get; set; }
    public decimal BaseBalance { get; set; }
}

public sealed class FinancialStatementDto
{
    public string StatementType { get; set; } = string.Empty;
    public DateTime? FromDate { get; set; }
    public DateTime? ToDate { get; set; }
    public List<FinancialStatementLineDto> Lines { get; set; } = [];
    public GeneralLedgerTotalsDto Totals { get; set; } = new();
}
