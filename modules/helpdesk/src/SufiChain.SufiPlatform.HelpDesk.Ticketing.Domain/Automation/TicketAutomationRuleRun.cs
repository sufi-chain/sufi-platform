using Volo.Abp.Domain.Entities.Auditing;
using Volo.Abp.MultiTenancy;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Automation;

public class TicketAutomationRuleRun : CreationAuditedEntity<Guid>, IMultiTenant
{
    public Guid? TenantId { get; protected set; }
    public Guid RuleId { get; protected set; }
    public Guid TicketId { get; protected set; }
    public TicketAutomationTriggerKind Trigger { get; protected set; }
    public TicketAutomationRunOutcome Outcome { get; protected set; }
    public int Depth { get; protected set; }
    public Guid ChainId { get; protected set; }
    public string? Message { get; protected set; }
    public DateTime StartedAt { get; protected set; }
    public DateTime FinishedAt { get; protected set; }
    public int ActionsApplied { get; protected set; }

    protected TicketAutomationRuleRun()
    {
    }

    public TicketAutomationRuleRun(
        Guid id,
        Guid? tenantId,
        Guid ruleId,
        Guid ticketId,
        TicketAutomationTriggerKind trigger,
        TicketAutomationRunOutcome outcome,
        int depth,
        Guid chainId,
        string? message,
        DateTime startedAt,
        DateTime finishedAt,
        int actionsApplied)
        : base(id)
    {
        TenantId = tenantId;
        RuleId = ruleId;
        TicketId = ticketId;
        Trigger = trigger;
        Outcome = outcome;
        Depth = depth;
        ChainId = chainId;
        Message = string.IsNullOrWhiteSpace(message) ? null : message.Trim();
        StartedAt = startedAt;
        FinishedAt = finishedAt;
        ActionsApplied = actionsApplied;
    }
}
