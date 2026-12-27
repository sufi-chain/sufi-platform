using Microsoft.AspNetCore.Authorization;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Permissions;
using SufiChain.SufiPlatform.SufiWorks.Projects;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.PriorityRules;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Repositories;
using SufiChain.SufiPlatform.Application.Dtos;
using SufiChain.SufiPlatform.Application.Services;

namespace SufiChain.SufiPlatform.SufiWorks.Ticketing.PriorityRules;

public class PriorityRuleAppService : SufiApplicationService, IPriorityRuleAppService
{
    private readonly IPriorityRuleRepository _repository;

    public PriorityRuleAppService(IPriorityRuleRepository repository)
    {
        _repository = repository;
    }

    [Authorize(TicketingPermissions.ManageRouting)]
    public virtual async Task<PriorityRuleDto> GetAsync(Guid id)
    {
        var rule = await _repository.GetAsync(id);
        await HelpDeskProjectAccessLookup.EnsureAsync(LazyServiceProvider, rule.ProjectId, allowUnscoped: true);
        return MapToDto(rule);
    }

    [Authorize(TicketingPermissions.ManageRouting)]
    public virtual async Task<PagedResultDto<PriorityRuleDto>> GetListAsync(GetPriorityRulesInput input)
    {
        var all = await _repository.GetActiveOrderedAsync(CurrentTenant.Id);

        var filtered = all.AsEnumerable();
        if (input.Condition.HasValue) filtered = filtered.Where(r => r.Condition == input.Condition.Value);
        if (input.ResultPriority.HasValue) filtered = filtered.Where(r => r.ResultPriority == input.ResultPriority.Value);
        if (input.IsActive.HasValue) filtered = filtered.Where(r => r.IsActive == input.IsActive.Value);
        if (input.TenantGlobalOnly)
        {
            filtered = filtered.Where(r => r.ProjectId == null);
        }
        else if (input.ProjectId.HasValue)
        {
            filtered = filtered.Where(r => r.ProjectId == input.ProjectId.Value);
        }

        filtered = await HelpDeskProjectAccessLookup.WhereConfiguredAsync(
            LazyServiceProvider,
            filtered,
            rule => rule.ProjectId,
            input.TenantGlobalOnly ? null : input.ProjectId);

        var paged = filtered.Skip(input.SkipCount).Take(input.MaxResultCount).ToList();
        return new PagedResultDto<PriorityRuleDto>(filtered.Count(), paged.Select(MapToDto).ToList());
    }

    [Authorize(TicketingPermissions.ManageRouting)]
    public virtual async Task<PriorityRuleDto> CreateAsync(CreatePriorityRuleDto input)
    {
        await HelpDeskProjectAccessLookup.EnsureAsync(LazyServiceProvider, input.ProjectId, allowUnscoped: true);
        var rule = new PriorityRule(
            GuidGenerator.Create(),
            CurrentTenant.Id,
            input.Name,
            input.Condition,
            input.ResultPriority,
            input.MatchValue,
            input.Order,
            input.ProjectId);

        await _repository.InsertAsync(rule, autoSave: true);
        return MapToDto(rule);
    }

    [Authorize(TicketingPermissions.ManageRouting)]
    public virtual async Task<PriorityRuleDto> UpdateAsync(Guid id, UpdatePriorityRuleDto input)
    {
        var rule = await _repository.GetAsync(id);
        await HelpDeskProjectAccessLookup.EnsureAsync(LazyServiceProvider, rule.ProjectId, allowUnscoped: true);
        await HelpDeskProjectAccessLookup.EnsureAsync(LazyServiceProvider, input.ProjectId, allowUnscoped: true);
        rule.SetName(input.Name);
        rule.SetCondition(input.Condition, input.MatchValue);
        rule.SetResultPriority(input.ResultPriority);
        rule.SetOrder(input.Order);
        rule.SetActive(input.IsActive);
        rule.SetProjectScope(input.ProjectId);
        await _repository.UpdateAsync(rule);
        return MapToDto(rule);
    }

    [Authorize(TicketingPermissions.ManageRouting)]
    public virtual async Task DeleteAsync(Guid id)
    {
        var rule = await _repository.GetAsync(id);
        await HelpDeskProjectAccessLookup.EnsureAsync(LazyServiceProvider, rule.ProjectId, allowUnscoped: true);
        await _repository.DeleteAsync(id);
    }

    [Authorize(TicketingPermissions.ManageRouting)]
    public virtual async Task SetActiveAsync(Guid id, bool active)
    {
        var rule = await _repository.GetAsync(id);
        await HelpDeskProjectAccessLookup.EnsureAsync(LazyServiceProvider, rule.ProjectId, allowUnscoped: true);
        rule.SetActive(active);
        await _repository.UpdateAsync(rule);
    }

    protected virtual PriorityRuleDto MapToDto(PriorityRule rule)
    {
        return new PriorityRuleDto
        {
            Id = rule.Id,
            TenantId = rule.TenantId,
            Name = rule.Name,
            Condition = rule.Condition,
            MatchValue = rule.MatchValue,
            ResultPriority = rule.ResultPriority,
            Order = rule.Order,
            IsActive = rule.IsActive,
            ProjectId = rule.ProjectId,
            CreationTime = rule.CreationTime,
            CreatorId = rule.CreatorId
        };
    }
}
