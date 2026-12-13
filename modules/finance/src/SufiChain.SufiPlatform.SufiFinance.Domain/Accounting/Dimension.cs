using Volo.Abp;
using Volo.Abp.Domain.Entities.Auditing;
using Volo.Abp.MultiTenancy;

namespace SufiChain.SufiPlatform.SufiFinance.Accounting;

/// <summary>
/// Tenant-defined analytical axis. The core does not hard-code departments,
/// projects, branches, or any other fixed dimension set.
/// </summary>
public class Dimension : FullAuditedAggregateRoot<Guid>, IMultiTenant
{
    private readonly List<DimensionValue> _values = [];

    public Guid? TenantId { get; private set; }
    public string Code { get; private set; } = string.Empty;
    public string Name { get; private set; } = string.Empty;
    public DimensionStatus Status { get; private set; }
    public IReadOnlyCollection<DimensionValue> Values => _values.AsReadOnly();

    protected Dimension()
    {
    }

    public Dimension(Guid id, Guid? tenantId, string code, string name) : base(id)
    {
        TenantId = tenantId;
        Code = NormalizeCode(code, SufiFinanceAccountingConsts.DimensionCodeLength);
        Name = NormalizeName(name);
        Status = DimensionStatus.Active;
    }

    public DimensionValue AddValue(Guid valueId, string code, string name)
    {
        EnsureActive();
        var normalizedCode = NormalizeCode(code, SufiFinanceAccountingConsts.DimensionValueCodeLength);
        if (_values.Any(item => string.Equals(item.Code, normalizedCode, StringComparison.OrdinalIgnoreCase)))
        {
            throw new BusinessException(SufiFinanceErrorCodes.AccountingCodeAlreadyExists)
                .WithData("Code", normalizedCode);
        }

        var value = new DimensionValue(valueId, Id, normalizedCode, name);
        _values.Add(value);
        return value;
    }

    public void Rename(string name)
    {
        EnsureActive();
        Name = NormalizeName(name);
    }

    public void RenameValue(Guid valueId, string name) =>
        GetValue(valueId).Rename(name);

    public void DeactivateValue(Guid valueId) =>
        GetValue(valueId).Deactivate();

    public void ActivateValue(Guid valueId)
    {
        EnsureActive();
        GetValue(valueId).Activate();
    }

    public void Activate() => Status = DimensionStatus.Active;

    public void Deactivate()
    {
        if (_values.Any(item => item.Status == DimensionStatus.Active))
        {
            throw new BusinessException(SufiFinanceErrorCodes.AccountingDimensionHasActiveValues)
                .WithData("DimensionId", Id);
        }

        Status = DimensionStatus.Inactive;
    }

    public DimensionValue GetValue(Guid valueId) =>
        _values.FirstOrDefault(item => item.Id == valueId)
        ?? throw new BusinessException(SufiFinanceErrorCodes.AccountingDimensionValueNotFound)
            .WithData("ValueId", valueId);

    private void EnsureActive()
    {
        if (Status != DimensionStatus.Active)
        {
            throw new BusinessException(SufiFinanceErrorCodes.AccountingParentInactive)
                .WithData("DimensionId", Id);
        }
    }

    private static string NormalizeCode(string value, int maxLength) =>
        Check.NotNullOrWhiteSpace(value, nameof(value), maxLength).Trim().ToUpperInvariant();

    private static string NormalizeName(string value) =>
        Check.NotNullOrWhiteSpace(value, nameof(value), SufiFinanceAccountingConsts.DimensionNameLength).Trim();
}
