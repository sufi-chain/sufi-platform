using System.ComponentModel.DataAnnotations;
using SufiChain.SufiPlatform.Application.Dtos;

namespace SufiChain.SufiPlatform.SufiFinance.Accounting;

public sealed class AccountDto : EntityDto<Guid>
{
    public Guid ChartOfAccountsId { get; set; }
    public Guid? ParentId { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public AccountType Type { get; set; }
    public AccountStatus Status { get; set; }
    public bool IsPostingAllowed { get; set; }
}

public sealed class ChartOfAccountsDto : FullAuditedEntityDto<Guid>
{
    public string Name { get; set; } = string.Empty;
    public string BaseCurrencyCode { get; set; } = string.Empty;
    public List<AccountDto> Accounts { get; set; } = [];
}

public sealed class CreateChartOfAccountsDto
{
    [Required, StringLength(SufiFinanceAccountingConsts.AccountNameLength)]
    public string Name { get; set; } = string.Empty;

    [Required, StringLength(SufiFinanceConsts.CurrencyCodeLength)]
    public string BaseCurrencyCode { get; set; } = string.Empty;
}

public sealed class AddAccountDto
{
    [Required, StringLength(SufiFinanceAccountingConsts.AccountCodeLength)]
    public string Code { get; set; } = string.Empty;

    [Required, StringLength(SufiFinanceAccountingConsts.AccountNameLength)]
    public string Name { get; set; } = string.Empty;

    public AccountType Type { get; set; }
    public Guid? ParentId { get; set; }
    public bool IsPostingAllowed { get; set; } = true;
}

public sealed class RenameAccountDto
{
    [Required, StringLength(SufiFinanceAccountingConsts.AccountNameLength)]
    public string Name { get; set; } = string.Empty;
}

public sealed class MoveAccountDto
{
    public Guid? ParentId { get; set; }
}

public sealed class SetPostingAllowedDto
{
    public bool IsPostingAllowed { get; set; }
}

public sealed class GetAccountingListInput : PagedAndSortedResultRequestDto
{
    public string? Filter { get; set; }
}

public sealed class DimensionValueDto : EntityDto<Guid>
{
    public Guid DimensionId { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public DimensionStatus Status { get; set; }
}

public sealed class DimensionDto : FullAuditedEntityDto<Guid>
{
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public DimensionStatus Status { get; set; }
    public List<DimensionValueDto> Values { get; set; } = [];
}

public sealed class CreateDimensionDto
{
    [Required, StringLength(SufiFinanceAccountingConsts.DimensionCodeLength)]
    public string Code { get; set; } = string.Empty;

    [Required, StringLength(SufiFinanceAccountingConsts.DimensionNameLength)]
    public string Name { get; set; } = string.Empty;
}

public sealed class AddDimensionValueDto
{
    [Required, StringLength(SufiFinanceAccountingConsts.DimensionValueCodeLength)]
    public string Code { get; set; } = string.Empty;

    [Required, StringLength(SufiFinanceAccountingConsts.DimensionValueNameLength)]
    public string Name { get; set; } = string.Empty;
}

public sealed class RenameValueDto
{
    [Required, StringLength(SufiFinanceAccountingConsts.DimensionValueNameLength)]
    public string Name { get; set; } = string.Empty;
}

public sealed class FiscalPeriodDto : EntityDto<Guid>
{
    public Guid FiscalYearId { get; set; }
    public string Name { get; set; } = string.Empty;
    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }
    public FiscalPeriodStatus Status { get; set; }
}

public sealed class FiscalYearDto : FullAuditedEntityDto<Guid>
{
    public string Name { get; set; } = string.Empty;
    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }
    public List<FiscalPeriodDto> Periods { get; set; } = [];
}

public sealed class CreateFiscalYearDto
{
    [Required, StringLength(SufiFinanceAccountingConsts.AccountNameLength)]
    public string Name { get; set; } = string.Empty;
    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }
}

public sealed class AddFiscalPeriodDto
{
    [Required, StringLength(SufiFinanceAccountingConsts.AccountNameLength)]
    public string Name { get; set; } = string.Empty;
    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }
}

public sealed class JournalDto : FullAuditedEntityDto<Guid>
{
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public bool IsActive { get; set; }
}

public sealed class CreateJournalDto
{
    [Required, StringLength(SufiFinanceAccountingConsts.AccountCodeLength)]
    public string Code { get; set; } = string.Empty;
    [Required, StringLength(SufiFinanceAccountingConsts.AccountNameLength)]
    public string Name { get; set; } = string.Empty;
}

public sealed class RenameJournalDto
{
    [Required, StringLength(SufiFinanceAccountingConsts.AccountNameLength)]
    public string Name { get; set; } = string.Empty;
}

public sealed class PostingRuleLineDto
{
    public Guid AccountId { get; set; }
    public PostingRuleSide Side { get; set; }
    public decimal AmountMultiplier { get; set; }
}

public sealed class PostingRuleDto : FullAuditedEntityDto<Guid>
{
    public string RuleKey { get; set; } = string.Empty;
    public string SourceType { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public Guid JournalId { get; set; }
    public bool IsActive { get; set; }
    public List<PostingRuleLineDto> Lines { get; set; } = [];
}

public sealed class CreatePostingRuleLineDto
{
    public Guid AccountId { get; set; }
    public PostingRuleSide Side { get; set; }
    public decimal AmountMultiplier { get; set; } = 1m;
}

public sealed class CreatePostingRuleDto
{
    [Required, StringLength(SufiFinanceAccountingConsts.PostingRuleKeyLength)]
    public string RuleKey { get; set; } = string.Empty;
    [Required, StringLength(SufiFinanceAccountingConsts.SourceTypeLength)]
    public string SourceType { get; set; } = string.Empty;
    [Required, StringLength(SufiFinanceAccountingConsts.PostingRuleNameLength)]
    public string Name { get; set; } = string.Empty;
    public Guid JournalId { get; set; }
    public List<CreatePostingRuleLineDto> Lines { get; set; } = [];
}

public sealed class ReplacePostingRuleLinesDto
{
    public List<CreatePostingRuleLineDto> Lines { get; set; } = [];
}
