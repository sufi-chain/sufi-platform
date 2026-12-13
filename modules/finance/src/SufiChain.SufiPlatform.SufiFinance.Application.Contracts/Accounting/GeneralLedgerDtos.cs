using System.ComponentModel.DataAnnotations;
using SufiChain.SufiPlatform.Application.Dtos;

namespace SufiChain.SufiPlatform.SufiFinance.Accounting;

public class GetGeneralLedgerInput : PagedAndSortedResultRequestDto
{
    public Guid? ChartOfAccountsId { get; set; }
    public Guid? FiscalPeriodId { get; set; }
    public Guid? AccountId { get; set; }
    public DateTime? FromDate { get; set; }
    public DateTime? ToDate { get; set; }

    [StringLength(SufiFinanceConsts.CurrencyCodeLength)]
    public string? CurrencyCode { get; set; }

    [StringLength(SufiFinanceConsts.CurrencyCodeLength)]
    public string? BaseCurrencyCode { get; set; }

    public Guid? DimensionId { get; set; }
    public Guid? DimensionValueId { get; set; }
}

public sealed class GeneralLedgerAccountBalanceDto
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

public sealed class GeneralLedgerLineDto : EntityDto<Guid>
{
    public Guid JournalEntryId { get; set; }
    public Guid AccountId { get; set; }
    public Guid ChartOfAccountsId { get; set; }
    public Guid JournalId { get; set; }
    public Guid FiscalPeriodId { get; set; }
    public string EntryNumber { get; set; } = string.Empty;
    public DateTime EntryDate { get; set; }
    public DateTime PostedAt { get; set; }
    public string CurrencyCode { get; set; } = string.Empty;
    public string BaseCurrencyCode { get; set; } = string.Empty;
    public decimal DebitAmount { get; set; }
    public decimal CreditAmount { get; set; }
    public decimal BaseDebitAmount { get; set; }
    public decimal BaseCreditAmount { get; set; }
    public string SourceType { get; set; } = string.Empty;
    public string SourceId { get; set; } = string.Empty;
    public Guid? SourceEventId { get; set; }
    public string? Description { get; set; }
}

public sealed class GeneralLedgerTotalsDto
{
    public decimal DebitAmount { get; set; }
    public decimal CreditAmount { get; set; }
    public decimal Balance { get; set; }
    public decimal BaseDebitAmount { get; set; }
    public decimal BaseCreditAmount { get; set; }
    public decimal BaseBalance { get; set; }
}

public sealed class GeneralLedgerTrialBalanceDto
{
    public List<GeneralLedgerAccountBalanceDto> Accounts { get; set; } = [];
    public GeneralLedgerTotalsDto Totals { get; set; } = new();
}
