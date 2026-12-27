using Microsoft.AspNetCore.Authorization;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Permissions;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Repositories;
using SufiChain.SufiPlatform.SufiWorks.Projects;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Sla;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Tickets;
using SufiChain.SufiPlatform.Application.Dtos;
using SufiChain.SufiPlatform.Application.Services;

namespace SufiChain.SufiPlatform.SufiWorks.Ticketing.Sla;

public class SlaPolicyAppService : SufiApplicationService, ISlaPolicyAppService
{
    private readonly ISlaPolicyRepository _repository;

    public SlaPolicyAppService(ISlaPolicyRepository repository)
    {
        _repository = repository;
    }

    [Authorize(TicketingPermissions.ManageSla)]
    public virtual async Task<SlaPolicyDto> GetAsync(Guid id)
    {
        var policy = await _repository.GetAsync(id);
        await HelpDeskProjectAccessLookup.EnsureAsync(LazyServiceProvider, policy.ProjectId, allowUnscoped: true);
        return MapToDto(policy);
    }

    [Authorize(TicketingPermissions.ManageSla)]
    public virtual async Task<PagedResultDto<SlaPolicyDto>> GetListAsync(GetSlaPoliciesInput input)
    {
        var all = await _repository.GetListAsync(includeDetails: true);

        var filtered = all.AsEnumerable();
        if (input.TenantGlobalOnly)
        {
            filtered = filtered.Where(p => p.ProjectId == null);
        }
        else if (input.ProjectId.HasValue)
        {
            filtered = filtered.Where(p => p.ProjectId == input.ProjectId.Value);
        }
        if (input.CategoryId.HasValue) filtered = filtered.Where(p => p.CategoryId == input.CategoryId.Value);
        if (input.IsActive.HasValue) filtered = filtered.Where(p => p.IsActive == input.IsActive.Value);
        filtered = await HelpDeskProjectAccessLookup.WhereConfiguredAsync(
            LazyServiceProvider,
            filtered,
            policy => policy.ProjectId,
            input.TenantGlobalOnly ? null : input.ProjectId);

        var paged = filtered
            .OrderBy(p => p.Name)
            .ThenBy(p => p.Id)
            .Skip(input.SkipCount).Take(input.MaxResultCount).ToList();
        return new PagedResultDto<SlaPolicyDto>(filtered.Count(), paged.Select(MapToDto).ToList());
    }

    [Authorize(TicketingPermissions.ManageSla)]
    public virtual async Task<SlaPolicyDto> CreateAsync(CreateSlaPolicyDto input)
    {
        await HelpDeskProjectAccessLookup.EnsureAsync(LazyServiceProvider, input.ProjectId, allowUnscoped: true);
        var policy = new SlaPolicy(
            GuidGenerator.Create(),
            CurrentTenant.Id,
            input.Name,
            input.CalendarId,
            input.AtRiskPercent,
            input.ProjectId,
            input.CategoryId);

        foreach (var target in input.Targets)
        {
            policy.SetTarget(GuidGenerator.Create(), target.Priority, target.ResponseMinutes, target.ResolutionMinutes);
        }

        await _repository.InsertAsync(policy, autoSave: true);
        return MapToDto(policy);
    }

    [Authorize(TicketingPermissions.ManageSla)]
    public virtual async Task<SlaPolicyDto> UpdateAsync(Guid id, UpdateSlaPolicyDto input)
    {
        var policy = await _repository.GetAsync(id);
        await HelpDeskProjectAccessLookup.EnsureAsync(LazyServiceProvider, policy.ProjectId, allowUnscoped: true);
        await HelpDeskProjectAccessLookup.EnsureAsync(LazyServiceProvider, input.ProjectId, allowUnscoped: true);
        policy.SetName(input.Name);
        policy.SetCalendar(input.CalendarId, input.AtRiskPercent);
        policy.SetScope(input.ProjectId, input.CategoryId);
        policy.SetActive(input.IsActive);

        foreach (var target in input.Targets)
        {
            policy.SetTarget(GuidGenerator.Create(), target.Priority, target.ResponseMinutes, target.ResolutionMinutes);
        }

        await _repository.UpdateAsync(policy);
        return MapToDto(policy);
    }

    [Authorize(TicketingPermissions.ManageSla)]
    public virtual async Task DeleteAsync(Guid id)
    {
        var policy = await _repository.GetAsync(id);
        await HelpDeskProjectAccessLookup.EnsureAsync(LazyServiceProvider, policy.ProjectId, allowUnscoped: true);
        await _repository.DeleteAsync(id);
    }

    [Authorize(TicketingPermissions.ManageSla)]
    public virtual async Task SetActiveAsync(Guid id, bool active)
    {
        var policy = await _repository.GetAsync(id);
        await HelpDeskProjectAccessLookup.EnsureAsync(LazyServiceProvider, policy.ProjectId, allowUnscoped: true);
        policy.SetActive(active);
        await _repository.UpdateAsync(policy);
    }

    [Authorize(TicketingPermissions.ManageSla)]
    public virtual async Task<SlaPolicyDto> SetTargetAsync(Guid id, SlaTargetInputDto target)
    {
        var policy = await _repository.GetAsync(id);
        await HelpDeskProjectAccessLookup.EnsureAsync(LazyServiceProvider, policy.ProjectId, allowUnscoped: true);
        policy.SetTarget(GuidGenerator.Create(), target.Priority, target.ResponseMinutes, target.ResolutionMinutes);
        await _repository.UpdateAsync(policy);
        return MapToDto(policy);
    }

    [Authorize(TicketingPermissions.ManageSla)]
    public virtual async Task<SlaPolicyDto> RemoveTargetAsync(Guid id, TicketPriority priority)
    {
        var policy = await _repository.GetAsync(id);
        await HelpDeskProjectAccessLookup.EnsureAsync(LazyServiceProvider, policy.ProjectId, allowUnscoped: true);
        policy.RemoveTarget(priority);
        await _repository.UpdateAsync(policy);
        return MapToDto(policy);
    }

    protected virtual SlaPolicyDto MapToDto(SlaPolicy policy)
    {
        return new SlaPolicyDto
        {
            Id = policy.Id,
            TenantId = policy.TenantId,
            Name = policy.Name,
            CalendarId = policy.CalendarId,
            AtRiskPercent = policy.AtRiskPercent,
            ProjectId = policy.ProjectId,
            CategoryId = policy.CategoryId,
            IsActive = policy.IsActive,
            Targets = policy.Targets.Select(t => new SlaTargetDto
            {
                Id = t.Id,
                Priority = t.Priority,
                ResponseMinutes = t.ResponseMinutes,
                ResolutionMinutes = t.ResolutionMinutes
            }).ToList(),
            CreationTime = policy.CreationTime,
            CreatorId = policy.CreatorId
        };
    }
}
