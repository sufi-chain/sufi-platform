using SufiChain.SufiPlatform.HelpDesk.Ticketing;
using Volo.Abp;
using Volo.Abp.Domain.Entities.Auditing;
using Volo.Abp.MultiTenancy;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Budgets;

public class BudgetManualCostLine : FullAuditedAggregateRoot<Guid>, IMultiTenant
{
    public Guid? TenantId { get; protected set; }

    public Guid ProjectId { get; protected set; }

    public Guid? EpicTicketId { get; protected set; }

    public DateTime CostDate { get; protected set; }

    public decimal Amount { get; protected set; }

    public HelpDeskBudgetCurrency Currency { get; protected set; }

    public string Description { get; protected set; } = string.Empty;

    protected BudgetManualCostLine()
    {
    }

    public BudgetManualCostLine(
        Guid id,
        Guid? tenantId,
        Guid projectId,
        Guid? epicTicketId,
        DateTime costDate,
        decimal amount,
        HelpDeskBudgetCurrency currency,
        string description)
        : base(id)
    {
        TenantId = tenantId;
        ProjectId = projectId;
        EpicTicketId = epicTicketId is { } epic && epic != Guid.Empty ? epic : null;
        CostDate = costDate;
        HelpDeskBudgetRules.EnsureCurrency(currency);
        if (amount <= 0)
        {
            throw new BusinessException(TicketingErrorCodes.ManualCostInvalid);
        }

        Amount = amount;
        Currency = currency;
        if (string.IsNullOrWhiteSpace(description))
        {
            throw new BusinessException(TicketingErrorCodes.ManualCostDescriptionRequired);
        }

        Description = Check.Length(
            description.Trim(),
            nameof(description),
            TicketingConsts.MaxManualCostDescriptionLength);
    }
}
