using Volo.Abp;
using Volo.Abp.Domain.Entities;

namespace SufiChain.SufiPlatform.SufiFinance.Accounting;

public class DimensionValue : Entity<Guid>
{
    public Guid DimensionId { get; private set; }
    public string Code { get; private set; } = string.Empty;
    public string Name { get; private set; } = string.Empty;
    public DimensionStatus Status { get; private set; }

    protected DimensionValue()
    {
    }

    internal DimensionValue(Guid id, Guid dimensionId, string code, string name) : base(id)
    {
        DimensionId = dimensionId;
        Code = Check.NotNullOrWhiteSpace(
            code,
            nameof(code),
            SufiFinanceAccountingConsts.DimensionValueCodeLength).Trim().ToUpperInvariant();
        Name = Check.NotNullOrWhiteSpace(
            name,
            nameof(name),
            SufiFinanceAccountingConsts.DimensionValueNameLength).Trim();
        Status = DimensionStatus.Active;
    }

    internal void Rename(string name) =>
        Name = Check.NotNullOrWhiteSpace(
            name,
            nameof(name),
            SufiFinanceAccountingConsts.DimensionValueNameLength).Trim();

    internal void Activate() => Status = DimensionStatus.Active;

    internal void Deactivate() => Status = DimensionStatus.Inactive;
}
