using Microsoft.AspNetCore.Authorization;
using SufiChain.SufiPlatform.Application.Dtos;
using SufiChain.SufiPlatform.Application.Services;
using SufiChain.SufiPlatform.HelpDesk.Projects;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Automation;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Permissions;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Repositories;
using Volo.Abp;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Automation;

public class TicketAutomationRuleAppService : SufiApplicationService, ITicketAutomationRuleAppService
{
    private readonly ITicketAutomationRuleRepository _rules;
    private readonly ITicketAutomationRuleRunRepository _runs;

    public TicketAutomationRuleAppService(
        ITicketAutomationRuleRepository rules,
        ITicketAutomationRuleRunRepository runs)
    {
        _rules = rules;
        _runs = runs;
    }

    [Authorize(TicketingPermissions.ManageAutomation)]
    public virtual async Task<TicketAutomationRuleDto> GetAsync(Guid id)
    {
        var rule = await FindAsync(id);
        await HelpDeskProjectAccessLookup.EnsureAsync(LazyServiceProvider, rule.ProjectId, allowUnscoped: true);
        return Map(rule);
    }

    [Authorize(TicketingPermissions.ManageAutomation)]
    public virtual async Task<PagedResultDto<TicketAutomationRuleDto>> GetListAsync(GetTicketAutomationRulesInput input)
    {
        var all = await _rules.GetListWithDetailsAsync();
        IEnumerable<TicketAutomationRule> filtered = all.OrderBy(item => item.SortOrder).ThenBy(item => item.Name);
        if (input.Trigger.HasValue)
        {
            filtered = filtered.Where(item => item.Trigger == input.Trigger.Value);
        }

        if (input.IsEnabled.HasValue)
        {
            filtered = filtered.Where(item => item.IsEnabled == input.IsEnabled.Value);
        }

        if (input.TenantGlobalOnly)
        {
            filtered = filtered.Where(item => item.ProjectId == null);
        }
        else if (input.ProjectId.HasValue)
        {
            filtered = filtered.Where(item => item.ProjectId == input.ProjectId.Value);
        }

        filtered = await HelpDeskProjectAccessLookup.WhereConfiguredAsync(
            LazyServiceProvider,
            filtered,
            rule => rule.ProjectId,
            input.TenantGlobalOnly ? null : input.ProjectId);

        var list = filtered.ToList();
        var page = list.Skip(input.SkipCount).Take(input.MaxResultCount).Select(Map).ToList();
        return new PagedResultDto<TicketAutomationRuleDto>(list.Count, page);
    }

    [Authorize(TicketingPermissions.ManageAutomation)]
    public virtual async Task<TicketAutomationRuleDto> CreateAsync(CreateTicketAutomationRuleDto input)
    {
        await HelpDeskProjectAccessLookup.EnsureAsync(LazyServiceProvider, input.ProjectId, allowUnscoped: true);
        var rule = new TicketAutomationRule(GuidGenerator.Create(), CurrentTenant.Id, input.Name, input.Trigger, input.SortOrder, input.ProjectId);
        Apply(rule, input);
        await _rules.InsertAsync(rule, autoSave: true);
        return Map(rule);
    }

    [Authorize(TicketingPermissions.ManageAutomation)]
    public virtual async Task<TicketAutomationRuleDto> UpdateAsync(Guid id, UpdateTicketAutomationRuleDto input)
    {
        var rule = await FindAsync(id);
        await HelpDeskProjectAccessLookup.EnsureAsync(LazyServiceProvider, rule.ProjectId, allowUnscoped: true);
        await HelpDeskProjectAccessLookup.EnsureAsync(LazyServiceProvider, input.ProjectId, allowUnscoped: true);
        rule.SetName(input.Name);
        rule.SetSortOrder(input.SortOrder);
        rule.SetProjectScope(input.ProjectId);
        Apply(rule, input);
        await _rules.UpdateAsync(rule, autoSave: true);
        return Map(rule);
    }

    [Authorize(TicketingPermissions.ManageAutomation)]
    public virtual async Task DeleteAsync(Guid id)
    {
        var rule = await FindAsync(id);
        await HelpDeskProjectAccessLookup.EnsureAsync(LazyServiceProvider, rule.ProjectId, allowUnscoped: true);
        await _rules.DeleteAsync(id);
    }

    [Authorize(TicketingPermissions.ManageAutomation)]
    public virtual async Task<List<TicketAutomationRuleRunDto>> GetRunsAsync(Guid id)
    {
        var rule = await FindAsync(id);
        await HelpDeskProjectAccessLookup.EnsureAsync(LazyServiceProvider, rule.ProjectId, allowUnscoped: true);
        var runs = await _runs.GetRecentByRuleAsync(id, 50);
        return runs.Select(run => new TicketAutomationRuleRunDto
        {
            Id = run.Id,
            RuleId = run.RuleId,
            TicketId = run.TicketId,
            Trigger = run.Trigger,
            Outcome = run.Outcome,
            Depth = run.Depth,
            ChainId = run.ChainId,
            Message = run.Message,
            StartedAt = run.StartedAt,
            FinishedAt = run.FinishedAt,
            ActionsApplied = run.ActionsApplied
        }).ToList();
    }

    protected virtual async Task<TicketAutomationRule> FindAsync(Guid id)
    {
        return await _rules.FindWithDetailsAsync(id)
            ?? throw new BusinessException(TicketingErrorCodes.AutomationRuleNotFound).WithData("Id", id);
    }

    protected virtual void Apply(TicketAutomationRule rule, CreateTicketAutomationRuleDto input)
    {
        rule.SetDescription(input.Description);
        rule.SetEnabled(input.IsEnabled);
        rule.SetTrigger(input.Trigger, input.FromWorkflowStatusId, input.ToWorkflowStatusId, input.ChangedField, input.ScheduleIntervalMinutes);
        var order = 0;
        rule.ReplaceConditions((input.Conditions ?? new List<TicketAutomationConditionDto>()).Select(item =>
            new TicketAutomationCondition(GuidGenerator.Create(), rule.Id, order++, item.Field, item.Operator, item.Value)).ToList());
        order = 0;
        rule.ReplaceActions((input.Actions ?? new List<TicketAutomationActionDto>()).Select(item =>
            new TicketAutomationAction(
                GuidGenerator.Create(),
                rule.Id,
                order++,
                item.Kind,
                item.ToWorkflowStatusId,
                item.AssigneeUserId,
                item.CommentBody,
                item.CommentIsInternal,
                item.SetField,
                item.SetFieldValue,
                item.NotifyAudience,
                item.NotifyUserId,
                item.NotifyMessage)).ToList());
    }

    protected virtual TicketAutomationRuleDto Map(TicketAutomationRule rule) => new()
    {
        Id = rule.Id,
        Name = rule.Name,
        Description = rule.Description,
        IsEnabled = rule.IsEnabled,
        ProjectId = rule.ProjectId,
        Trigger = rule.Trigger,
        FromWorkflowStatusId = rule.FromWorkflowStatusId,
        ToWorkflowStatusId = rule.ToWorkflowStatusId,
        ChangedField = rule.ChangedField,
        ScheduleIntervalMinutes = rule.ScheduleIntervalMinutes,
        LastScheduledAt = rule.LastScheduledAt,
        SortOrder = rule.SortOrder,
        Conditions = rule.Conditions.OrderBy(item => item.SortOrder).Select(item => new TicketAutomationConditionDto
        {
            Field = item.Field,
            Operator = item.Operator,
            Value = item.Value
        }).ToList(),
        Actions = rule.Actions.OrderBy(item => item.SortOrder).Select(item => new TicketAutomationActionDto
        {
            Kind = item.Kind,
            ToWorkflowStatusId = item.ToWorkflowStatusId,
            AssigneeUserId = item.AssigneeUserId,
            CommentBody = item.CommentBody,
            CommentIsInternal = item.CommentIsInternal,
            SetField = item.SetField,
            SetFieldValue = item.SetFieldValue,
            NotifyAudience = item.NotifyAudience,
            NotifyUserId = item.NotifyUserId,
            NotifyMessage = item.NotifyMessage
        }).ToList()
    };
}
