using Volo.Abp;
using Volo.Abp.Domain.Entities;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Automation;

public class TicketAutomationCondition : Entity<Guid>
{
    public Guid RuleId { get; protected set; }
    public int SortOrder { get; protected set; }
    public TicketAutomationField Field { get; protected set; }
    public TicketAutomationOperator Operator { get; protected set; }
    public string? Value { get; protected set; }

    protected TicketAutomationCondition()
    {
    }

    public TicketAutomationCondition(
        Guid id,
        Guid ruleId,
        int sortOrder,
        TicketAutomationField field,
        TicketAutomationOperator op,
        string? value)
        : base(id)
    {
        RuleId = ruleId;
        SortOrder = sortOrder;
        Field = field;
        Operator = op;
        Value = string.IsNullOrWhiteSpace(value)
            ? null
            : Check.Length(value.Trim(), nameof(value), TicketingConsts.MaxAutomationMatchValueLength);
    }
}
