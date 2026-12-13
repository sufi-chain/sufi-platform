using Volo.Abp;
using Volo.Abp.Domain.Entities.Auditing;
using Volo.Abp.MultiTenancy;

namespace SufiChain.SufiPlatform.SufiFinance.Accounting;

/// <summary>
/// Aggregate root for a fiscal calendar. Calendar calculation/localization is
/// intentionally outside this generic model.
/// </summary>
public class FiscalYear : FullAuditedAggregateRoot<Guid>, IMultiTenant
{
    private readonly List<FiscalPeriod> _periods = [];

    public Guid? TenantId { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public DateTime StartDate { get; private set; }
    public DateTime EndDate { get; private set; }
    public IReadOnlyCollection<FiscalPeriod> Periods => _periods.AsReadOnly();

    protected FiscalYear()
    {
    }

    public FiscalYear(
        Guid id,
        Guid? tenantId,
        string name,
        DateTime startDate,
        DateTime endDate) : base(id)
    {
        TenantId = tenantId;
        Name = Check.NotNullOrWhiteSpace(
            name,
            nameof(name),
            SufiFinanceAccountingConsts.AccountNameLength).Trim();
        if (endDate < startDate)
        {
            throw new BusinessException(SufiFinanceErrorCodes.AccountingFiscalPeriodInvalidDates);
        }

        StartDate = startDate;
        EndDate = endDate;
    }

    public FiscalPeriod AddPeriod(
        Guid periodId,
        string name,
        DateTime startDate,
        DateTime endDate)
    {
        if (startDate < StartDate || endDate > EndDate || endDate < startDate)
        {
            throw new BusinessException(SufiFinanceErrorCodes.AccountingFiscalPeriodInvalidDates);
        }

        if (_periods.Any(period => period.StartDate <= endDate && startDate <= period.EndDate))
        {
            throw new BusinessException(SufiFinanceErrorCodes.AccountingFiscalPeriodInvalidDates);
        }

        var period = new FiscalPeriod(periodId, Id, name, startDate, endDate);
        _periods.Add(period);
        return period;
    }

    public void ClosePeriod(Guid periodId) => GetPeriod(periodId).Close();

    public void LockPeriod(Guid periodId) => GetPeriod(periodId).Lock();

    public void ReopenPeriod(Guid periodId) => GetPeriod(periodId).Reopen();

    public FiscalPeriod GetPeriod(Guid periodId) =>
        _periods.FirstOrDefault(period => period.Id == periodId)
        ?? throw new BusinessException(SufiFinanceErrorCodes.AccountingFiscalPeriodNotOpen)
            .WithData("PeriodId", periodId);
}
