using Volo.Abp;
using Volo.Abp.Domain.Entities;

namespace SufiChain.SufiPlatform.SufiFinance.Accounting;

/// <summary>
/// A node in a tenant chart of accounts. Hierarchy depth is intentionally
/// unrestricted; localized presentations must not add fixed levels here.
/// </summary>
public class Account : Entity<Guid>
{
    public Guid ChartOfAccountsId { get; private set; }
    public Guid? ParentId { get; private set; }
    public string Code { get; private set; } = string.Empty;
    public string Name { get; private set; } = string.Empty;
    public AccountType Type { get; private set; }
    public AccountStatus Status { get; private set; }
    public bool IsPostingAllowed { get; private set; }

    protected Account()
    {
    }

    internal Account(
        Guid id,
        Guid chartOfAccountsId,
        Guid? parentId,
        string code,
        string name,
        AccountType type,
        bool isPostingAllowed) : base(id)
    {
        ChartOfAccountsId = chartOfAccountsId;
        ParentId = parentId;
        Code = NormalizeCode(code);
        Name = NormalizeName(name);
        Type = type;
        IsPostingAllowed = isPostingAllowed;
        Status = AccountStatus.Active;
    }

    internal void Rename(string name) => Name = NormalizeName(name);

    internal void MoveTo(Guid? parentId)
    {
        if (parentId == Id)
        {
            throw new BusinessException(SufiFinanceErrorCodes.AccountingAccountCannotBeItsOwnParent);
        }

        ParentId = parentId;
    }

    internal void SetPostingAllowed(bool isPostingAllowed) => IsPostingAllowed = isPostingAllowed;

    internal void Activate() => Status = AccountStatus.Active;

    internal void Deactivate() => Status = AccountStatus.Inactive;

    private static string NormalizeCode(string value) =>
        Check.NotNullOrWhiteSpace(value, nameof(value), SufiFinanceAccountingConsts.AccountCodeLength)
            .Trim()
            .ToUpperInvariant();

    private static string NormalizeName(string value) =>
        Check.NotNullOrWhiteSpace(value, nameof(value), SufiFinanceAccountingConsts.AccountNameLength).Trim();
}
