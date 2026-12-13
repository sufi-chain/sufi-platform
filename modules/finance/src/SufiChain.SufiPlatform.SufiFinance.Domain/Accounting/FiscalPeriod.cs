using Volo.Abp;
using Volo.Abp.Domain.Entities;

namespace SufiChain.SufiPlatform.SufiFinance.Accounting;

public class FiscalPeriod : Entity<Guid>
{
    public Guid FiscalYearId { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public DateTime StartDate { get; private set; }
    public DateTime EndDate { get; private set; }
    public FiscalPeriodStatus Status { get; private set; }

    protected FiscalPeriod()
    {
    }

    internal FiscalPeriod(
        Guid id,
        Guid fiscalYearId,
        string name,
        DateTime startDate,
        DateTime endDate) : base(id)
    {
        FiscalYearId = fiscalYearId;
        Name = Check.NotNullOrWhiteSpace(
            name,
            nameof(name),
            SufiFinanceAccountingConsts.AccountNameLength).Trim();
        SetDates(startDate, endDate);
        Status = FiscalPeriodStatus.Open;
    }

    internal void Close()
    {
        if (Status != FiscalPeriodStatus.Open)
        {
            throw new BusinessException(SufiFinanceErrorCodes.AccountingFiscalPeriodCannotReopen);
        }

        Status = FiscalPeriodStatus.Closed;
    }

    internal void Lock()
    {
        if (Status == FiscalPeriodStatus.Locked)
        {
            return;
        }

        if (Status != FiscalPeriodStatus.Closed)
        {
            throw new BusinessException(SufiFinanceErrorCodes.AccountingFiscalPeriodNotOpen);
        }

        Status = FiscalPeriodStatus.Locked;
    }

    internal void Reopen()
    {
        if (Status == FiscalPeriodStatus.Locked)
        {
            throw new BusinessException(SufiFinanceErrorCodes.AccountingFiscalPeriodCannotReopen);
        }

        Status = FiscalPeriodStatus.Open;
    }

    private void SetDates(DateTime startDate, DateTime endDate)
    {
        if (endDate < startDate)
        {
            throw new BusinessException(SufiFinanceErrorCodes.AccountingFiscalPeriodInvalidDates)
                .WithData("StartDate", startDate)
                .WithData("EndDate", endDate);
        }

        StartDate = startDate;
        EndDate = endDate;
    }
}
