using SufiChain.SufiPlatform.HelpDesk.Ticketing;
using Volo.Abp;
using Volo.Abp.Domain.Entities.Auditing;
using Volo.Abp.MultiTenancy;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Budgets;

public class ProjectBudget : FullAuditedAggregateRoot<Guid>, IMultiTenant
{
    public Guid? TenantId { get; protected set; }

    public Guid ProjectId { get; protected set; }

    /// <summary>
    /// Null is the project budget. A value is the epic ticket id.
    /// Issue types are owned by another lane, so this stays a ticket id with no issue-type column.
    /// </summary>
    public Guid? EpicTicketId { get; protected set; }

    public decimal? MoneyAmount { get; protected set; }

    public HelpDeskBudgetCurrency? Currency { get; protected set; }

    public decimal? HourAmount { get; protected set; }

    public DateTime? PeriodStart { get; protected set; }

    public DateTime? PeriodEnd { get; protected set; }

    public bool OverBudgetNotified { get; protected set; }

    /// <summary>
    /// True after the current forecast-only overrun has already been sent.
    /// Cleared when the budget leaves that state, so the next crossing sends again.
    /// </summary>
    public bool ForecastOverNotified { get; protected set; }

    protected ProjectBudget()
    {
    }

    public ProjectBudget(
        Guid id,
        Guid? tenantId,
        Guid projectId,
        Guid? epicTicketId,
        decimal? moneyAmount,
        HelpDeskBudgetCurrency? currency,
        decimal? hourAmount,
        DateTime? periodStart,
        DateTime? periodEnd)
        : base(id)
    {
        TenantId = tenantId;
        ProjectId = RequireProject(projectId);
        Apply(epicTicketId, moneyAmount, currency, hourAmount, periodStart, periodEnd);
    }

    public virtual void Change(
        Guid? epicTicketId,
        decimal? moneyAmount,
        HelpDeskBudgetCurrency? currency,
        decimal? hourAmount,
        DateTime? periodStart,
        DateTime? periodEnd)
    {
        Apply(epicTicketId, moneyAmount, currency, hourAmount, periodStart, periodEnd);
    }

    public virtual void MarkOverBudgetNotified() => OverBudgetNotified = true;

    public virtual void ClearOverBudgetNotified() => OverBudgetNotified = false;

    public virtual void MarkForecastOverNotified() => ForecastOverNotified = true;

    public virtual void ClearForecastOverNotified() => ForecastOverNotified = false;

    public virtual bool Covers(DateTime at)
    {
        if (PeriodStart.HasValue && at < PeriodStart.Value)
        {
            return false;
        }

        if (PeriodEnd.HasValue && at > PeriodEnd.Value)
        {
            return false;
        }

        return true;
    }

    private void Apply(
        Guid? epicTicketId,
        decimal? moneyAmount,
        HelpDeskBudgetCurrency? currency,
        decimal? hourAmount,
        DateTime? periodStart,
        DateTime? periodEnd)
    {
        HelpDeskBudgetRules.EnsureBudget(moneyAmount, currency, hourAmount, periodStart, periodEnd);
        EpicTicketId = epicTicketId is { } epic && epic != Guid.Empty ? epic : null;
        MoneyAmount = moneyAmount;
        Currency = moneyAmount.HasValue ? currency : null;
        HourAmount = hourAmount;
        PeriodStart = periodStart;
        PeriodEnd = periodEnd;
    }

    private static Guid RequireProject(Guid projectId)
    {
        if (projectId == Guid.Empty)
        {
            throw new BusinessException(TicketingErrorCodes.BudgetProjectNotFound);
        }

        return projectId;
    }
}
