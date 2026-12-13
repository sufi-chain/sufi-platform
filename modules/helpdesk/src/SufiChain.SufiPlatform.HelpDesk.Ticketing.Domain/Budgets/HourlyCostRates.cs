using SufiChain.SufiPlatform.HelpDesk.Ticketing;
using Volo.Abp;
using Volo.Abp.Domain.Entities.Auditing;
using Volo.Abp.MultiTenancy;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Budgets;

public class RoleHourlyCostRate : FullAuditedAggregateRoot<Guid>, IMultiTenant
{
    public Guid? TenantId { get; protected set; }

    public Guid ProjectId { get; protected set; }

    public Guid RoleId { get; protected set; }

    public decimal HourlyAmount { get; protected set; }

    public HelpDeskBudgetCurrency Currency { get; protected set; }

    public DateTime? EffectiveFrom { get; protected set; }

    public DateTime? EffectiveTo { get; protected set; }

    protected RoleHourlyCostRate()
    {
    }

    public RoleHourlyCostRate(
        Guid id,
        Guid? tenantId,
        Guid projectId,
        Guid roleId,
        decimal hourlyAmount,
        HelpDeskBudgetCurrency currency,
        DateTime? effectiveFrom,
        DateTime? effectiveTo)
        : base(id)
    {
        TenantId = tenantId;
        ProjectId = projectId;
        RoleId = roleId == Guid.Empty
            ? throw new BusinessException(TicketingErrorCodes.BudgetRateInvalid)
            : roleId;
        Apply(hourlyAmount, currency, effectiveFrom, effectiveTo);
    }

    public virtual bool Covers(DateTime at) => HelpDeskBudgetRules.Covers(EffectiveFrom, EffectiveTo, at);

    private void Apply(decimal hourlyAmount, HelpDeskBudgetCurrency currency, DateTime? effectiveFrom, DateTime? effectiveTo)
    {
        HelpDeskBudgetRules.EnsureRate(hourlyAmount, currency, effectiveFrom, effectiveTo);
        HourlyAmount = hourlyAmount;
        Currency = currency;
        EffectiveFrom = effectiveFrom;
        EffectiveTo = effectiveTo;
    }
}

public class PersonHourlyCostRate : FullAuditedAggregateRoot<Guid>, IMultiTenant
{
    public Guid? TenantId { get; protected set; }

    public Guid ProjectId { get; protected set; }

    public Guid UserId { get; protected set; }

    public decimal HourlyAmount { get; protected set; }

    public HelpDeskBudgetCurrency Currency { get; protected set; }

    public DateTime? EffectiveFrom { get; protected set; }

    public DateTime? EffectiveTo { get; protected set; }

    protected PersonHourlyCostRate()
    {
    }

    public PersonHourlyCostRate(
        Guid id,
        Guid? tenantId,
        Guid projectId,
        Guid userId,
        decimal hourlyAmount,
        HelpDeskBudgetCurrency currency,
        DateTime? effectiveFrom,
        DateTime? effectiveTo)
        : base(id)
    {
        TenantId = tenantId;
        ProjectId = projectId;
        UserId = userId == Guid.Empty
            ? throw new BusinessException(TicketingErrorCodes.BudgetRateInvalid)
            : userId;
        Apply(hourlyAmount, currency, effectiveFrom, effectiveTo);
    }

    public virtual bool Covers(DateTime at) => HelpDeskBudgetRules.Covers(EffectiveFrom, EffectiveTo, at);

    private void Apply(decimal hourlyAmount, HelpDeskBudgetCurrency currency, DateTime? effectiveFrom, DateTime? effectiveTo)
    {
        HelpDeskBudgetRules.EnsureRate(hourlyAmount, currency, effectiveFrom, effectiveTo);
        HourlyAmount = hourlyAmount;
        Currency = currency;
        EffectiveFrom = effectiveFrom;
        EffectiveTo = effectiveTo;
    }
}
