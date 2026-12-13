using Volo.Abp;
using Volo.Abp.Domain.Entities.Auditing;
using Volo.Abp.MultiTenancy;

namespace SufiChain.SufiPlatform.SufiFinance.Accounting;

/// <summary>
/// Aggregate root for a tenant's generic, arbitrary-depth chart of accounts.
/// </summary>
public class ChartOfAccounts : FullAuditedAggregateRoot<Guid>, IMultiTenant
{
    private readonly List<Account> _accounts = [];

    public Guid? TenantId { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public string BaseCurrencyCode { get; private set; } = string.Empty;
    public IReadOnlyCollection<Account> Accounts => _accounts.AsReadOnly();

    protected ChartOfAccounts()
    {
    }

    public ChartOfAccounts(
        Guid id,
        Guid? tenantId,
        string name,
        string baseCurrencyCode) : base(id)
    {
        TenantId = tenantId;
        Name = Check.NotNullOrWhiteSpace(name, nameof(name), SufiFinanceAccountingConsts.AccountNameLength).Trim();
        BaseCurrencyCode = NormalizeCurrency(baseCurrencyCode);
    }

    public Account AddAccount(
        Guid accountId,
        string code,
        string name,
        AccountType type,
        Guid? parentId = null,
        bool isPostingAllowed = true)
    {
        EnsureCodeIsUnique(code, null);
        var parent = FindAccount(parentId);
        if (parentId.HasValue && parent is null)
        {
            throw new BusinessException(SufiFinanceErrorCodes.AccountingParentNotFound)
                .WithData("ParentId", parentId);
        }

        if (parent is not null && parent.Status != AccountStatus.Active)
        {
            throw new BusinessException(SufiFinanceErrorCodes.AccountingParentInactive)
                .WithData("ParentId", parent.Id);
        }

        var account = new Account(accountId, Id, parentId, code, name, type, isPostingAllowed);
        _accounts.Add(account);
        return account;
    }

    public void RenameAccount(Guid accountId, string name) =>
        GetAccount(accountId).Rename(name);

    public void SetPostingAllowed(Guid accountId, bool isPostingAllowed) =>
        GetAccount(accountId).SetPostingAllowed(isPostingAllowed);

    public void MoveAccount(Guid accountId, Guid? parentId)
    {
        var account = GetAccount(accountId);
        if (parentId == account.Id)
        {
            throw new BusinessException(SufiFinanceErrorCodes.AccountingAccountCannotBeItsOwnParent);
        }

        var parent = FindAccount(parentId);
        if (parentId.HasValue && parent is null)
        {
            throw new BusinessException(SufiFinanceErrorCodes.AccountingParentNotFound)
                .WithData("ParentId", parentId);
        }

        if (parent is not null && parent.Status != AccountStatus.Active)
        {
            throw new BusinessException(SufiFinanceErrorCodes.AccountingParentInactive)
                .WithData("ParentId", parent.Id);
        }

        if (parent is not null && IsDescendantOf(parent.Id, account.Id))
        {
            throw new BusinessException(SufiFinanceErrorCodes.AccountingAccountCannotMoveBelowDescendant)
                .WithData("AccountId", account.Id)
                .WithData("ParentId", parent.Id);
        }

        account.MoveTo(parentId);
    }

    public void DeactivateAccount(Guid accountId)
    {
        var account = GetAccount(accountId);
        if (_accounts.Any(item => item.ParentId == account.Id && item.Status == AccountStatus.Active))
        {
            throw new BusinessException(SufiFinanceErrorCodes.AccountingAccountHasActiveChildren)
                .WithData("AccountId", account.Id);
        }

        account.Deactivate();
    }

    public void ActivateAccount(Guid accountId)
    {
        var account = GetAccount(accountId);
        if (account.ParentId.HasValue)
        {
            var parent = FindAccount(account.ParentId);
            if (parent is null)
            {
                throw new BusinessException(SufiFinanceErrorCodes.AccountingParentNotFound)
                    .WithData("ParentId", account.ParentId);
            }

            if (parent.Status != AccountStatus.Active)
            {
                throw new BusinessException(SufiFinanceErrorCodes.AccountingParentInactive)
                    .WithData("ParentId", parent.Id);
            }
        }

        account.Activate();
    }

    public Account GetAccount(Guid accountId) =>
        FindAccount(accountId)
        ?? throw new BusinessException(SufiFinanceErrorCodes.AccountingAccountNotFound)
            .WithData("AccountId", accountId);

    private Account? FindAccount(Guid? accountId) =>
        accountId.HasValue ? _accounts.FirstOrDefault(item => item.Id == accountId.Value) : null;

    private void EnsureCodeIsUnique(string code, Guid? currentAccountId)
    {
        var normalizedCode = Check.NotNullOrWhiteSpace(
                code,
                nameof(code),
                SufiFinanceAccountingConsts.AccountCodeLength)
            .Trim()
            .ToUpperInvariant();
        if (_accounts.Any(item =>
                item.Id != currentAccountId &&
                string.Equals(item.Code, normalizedCode, StringComparison.OrdinalIgnoreCase)))
        {
            throw new BusinessException(SufiFinanceErrorCodes.AccountingCodeAlreadyExists)
                .WithData("Code", normalizedCode);
        }
    }

    private bool IsDescendantOf(Guid candidateId, Guid ancestorId)
    {
        var current = FindAccount(candidateId);
        while (current is not null && current.ParentId.HasValue)
        {
            if (current.ParentId == ancestorId)
            {
                return true;
            }

            current = FindAccount(current.ParentId);
        }

        return false;
    }

    private static string NormalizeCurrency(string value) =>
        Check.NotNullOrWhiteSpace(value, nameof(value), SufiFinanceConsts.CurrencyCodeLength)
            .Trim()
            .ToUpperInvariant();
}
