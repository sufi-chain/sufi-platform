using System.ComponentModel.DataAnnotations;
using SufiChain.SufiPlatform.Application.Dtos;

namespace SufiChain.SufiPlatform.SufiFinance.Accounting;

public sealed class JournalEntryLineInput
{
    [Required]
    public Guid AccountId { get; set; }
    public decimal DebitAmount { get; set; }
    public decimal CreditAmount { get; set; }
    public decimal BaseDebitAmount { get; set; }
    public decimal BaseCreditAmount { get; set; }
    public List<DimensionAssignment> Dimensions { get; set; } = [];
    [StringLength(SufiFinanceAccountingConsts.JournalLineDescriptionLength)]
    public string? Description { get; set; }
}

public sealed class CreateJournalEntryDto
{
    [Required] public Guid ChartOfAccountsId { get; set; }
    [Required] public Guid JournalId { get; set; }
    [Required] public Guid FiscalYearId { get; set; }
    [Required] public Guid FiscalPeriodId { get; set; }
    [Required, StringLength(SufiFinanceAccountingConsts.JournalEntryNumberLength)]
    public string EntryNumber { get; set; } = string.Empty;
    public DateTime EntryDate { get; set; }
    [Required, StringLength(SufiFinanceConsts.CurrencyCodeLength)]
    public string CurrencyCode { get; set; } = string.Empty;
    [Required, StringLength(SufiFinanceConsts.CurrencyCodeLength)]
    public string BaseCurrencyCode { get; set; } = string.Empty;
    [Required, StringLength(SufiFinanceAccountingConsts.SourceTypeLength)]
    public string SourceType { get; set; } = string.Empty;
    [Required, StringLength(SufiFinanceAccountingConsts.SourceIdLength)]
    public string SourceId { get; set; } = string.Empty;
    public Guid? SourceEventId { get; set; }
    [StringLength(SufiFinanceAccountingConsts.JournalLineDescriptionLength)]
    public string? Description { get; set; }
    [MinLength(2)] public List<JournalEntryLineInput> Lines { get; set; } = [];
}

public sealed class JournalEntryLineDto : EntityDto<Guid>
{
    public Guid JournalEntryId { get; set; }
    public Guid AccountId { get; set; }
    public decimal DebitAmount { get; set; }
    public decimal CreditAmount { get; set; }
    public decimal BaseDebitAmount { get; set; }
    public decimal BaseCreditAmount { get; set; }
    public string CurrencyCode { get; set; } = string.Empty;
    public string BaseCurrencyCode { get; set; } = string.Empty;
    public string? Description { get; set; }
    public List<DimensionAssignment> Dimensions { get; set; } = [];
}

public sealed class JournalEntryDto : FullAuditedEntityDto<Guid>
{
    public Guid JournalId { get; set; }
    public Guid FiscalPeriodId { get; set; }
    public string EntryNumber { get; set; } = string.Empty;
    public DateTime EntryDate { get; set; }
    public string CurrencyCode { get; set; } = string.Empty;
    public string BaseCurrencyCode { get; set; } = string.Empty;
    public string? Description { get; set; }
    public JournalEntryStatus Status { get; set; }
    public DateTime? PostedAt { get; set; }
    public Guid? ReversalOfEntryId { get; set; }
    public AccountingSourceReference SourceReference { get; set; } = null!;
    public List<JournalEntryLineDto> Lines { get; set; } = [];
}
