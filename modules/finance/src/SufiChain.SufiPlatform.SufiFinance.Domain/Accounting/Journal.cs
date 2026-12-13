using Volo.Abp;
using Volo.Abp.Domain.Entities.Auditing;
using Volo.Abp.MultiTenancy;

namespace SufiChain.SufiPlatform.SufiFinance.Accounting;

/// <summary>
/// Defines the journal in which accounting entries are recorded.
/// </summary>
public class Journal : FullAuditedAggregateRoot<Guid>, IMultiTenant
{
    public Guid? TenantId { get; private set; }
    public string Code { get; private set; } = string.Empty;
    public string Name { get; private set; } = string.Empty;
    public bool IsActive { get; private set; }

    protected Journal()
    {
    }

    public Journal(Guid id, Guid? tenantId, string code, string name) : base(id)
    {
        TenantId = tenantId;
        Code = NormalizeCode(code);
        Name = Check.NotNullOrWhiteSpace(
            name,
            nameof(name),
            SufiFinanceAccountingConsts.AccountNameLength).Trim();
        IsActive = true;
    }

    public void Rename(string name) =>
        Name = Check.NotNullOrWhiteSpace(
            name,
            nameof(name),
            SufiFinanceAccountingConsts.AccountNameLength).Trim();

    public void Activate() => IsActive = true;

    public void Deactivate() => IsActive = false;

    private static string NormalizeCode(string value) =>
        Check.NotNullOrWhiteSpace(
            value,
            nameof(value),
            SufiFinanceAccountingConsts.AccountCodeLength).Trim().ToUpperInvariant();
}
