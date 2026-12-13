using SufiChain.SufiPlatform.Application.Dtos;
using SufiChain.SufiPlatform.Application.Services;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Automation;

public class TicketAutomationConditionDto
{
    public TicketAutomationField Field { get; set; }
    public TicketAutomationOperator Operator { get; set; }
    public string? Value { get; set; }
}

public class TicketAutomationActionDto
{
    public TicketAutomationActionKind Kind { get; set; }
    public Guid? ToWorkflowStatusId { get; set; }
    public Guid? AssigneeUserId { get; set; }
    public string? CommentBody { get; set; }
    public bool CommentIsInternal { get; set; } = true;
    public TicketAutomationField? SetField { get; set; }
    public string? SetFieldValue { get; set; }
    public TicketAutomationNotifyAudience NotifyAudience { get; set; }
    public Guid? NotifyUserId { get; set; }
    public string? NotifyMessage { get; set; }
}

public class TicketAutomationRuleDto : EntityDto<Guid>
{
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public bool IsEnabled { get; set; }
    public Guid? ProjectId { get; set; }
    public TicketAutomationTriggerKind Trigger { get; set; }
    public Guid? FromWorkflowStatusId { get; set; }
    public Guid? ToWorkflowStatusId { get; set; }
    public TicketAutomationField? ChangedField { get; set; }
    public int? ScheduleIntervalMinutes { get; set; }
    public DateTime? LastScheduledAt { get; set; }
    public int SortOrder { get; set; }
    public List<TicketAutomationConditionDto> Conditions { get; set; } = new();
    public List<TicketAutomationActionDto> Actions { get; set; } = new();
}

public class CreateTicketAutomationRuleDto
{
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public bool IsEnabled { get; set; } = true;
    public Guid? ProjectId { get; set; }
    public TicketAutomationTriggerKind Trigger { get; set; }
    public Guid? FromWorkflowStatusId { get; set; }
    public Guid? ToWorkflowStatusId { get; set; }
    public TicketAutomationField? ChangedField { get; set; }
    public int? ScheduleIntervalMinutes { get; set; }
    public int SortOrder { get; set; }
    public List<TicketAutomationConditionDto> Conditions { get; set; } = new();
    public List<TicketAutomationActionDto> Actions { get; set; } = new();
}

public class UpdateTicketAutomationRuleDto : CreateTicketAutomationRuleDto
{
}

public class GetTicketAutomationRulesInput : PagedAndSortedResultRequestDto
{
    public Guid? ProjectId { get; set; }
    public bool TenantGlobalOnly { get; set; }
    public TicketAutomationTriggerKind? Trigger { get; set; }
    public bool? IsEnabled { get; set; }
}

public class TicketAutomationRuleRunDto : EntityDto<Guid>
{
    public Guid RuleId { get; set; }
    public Guid TicketId { get; set; }
    public TicketAutomationTriggerKind Trigger { get; set; }
    public TicketAutomationRunOutcome Outcome { get; set; }
    public int Depth { get; set; }
    public Guid ChainId { get; set; }
    public string? Message { get; set; }
    public DateTime StartedAt { get; set; }
    public DateTime FinishedAt { get; set; }
    public int ActionsApplied { get; set; }
}

public interface ITicketAutomationRuleAppService : IApplicationService
{
    Task<TicketAutomationRuleDto> GetAsync(Guid id);

    Task<PagedResultDto<TicketAutomationRuleDto>> GetListAsync(GetTicketAutomationRulesInput input);

    Task<TicketAutomationRuleDto> CreateAsync(CreateTicketAutomationRuleDto input);

    Task<TicketAutomationRuleDto> UpdateAsync(Guid id, UpdateTicketAutomationRuleDto input);

    Task DeleteAsync(Guid id);

    Task<List<TicketAutomationRuleRunDto>> GetRunsAsync(Guid id);
}
