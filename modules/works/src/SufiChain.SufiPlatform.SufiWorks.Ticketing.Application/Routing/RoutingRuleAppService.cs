using Microsoft.AspNetCore.Authorization;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Permissions;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Repositories;
using SufiChain.SufiPlatform.SufiWorks.Projects;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Routing;
using SufiChain.SufiPlatform.Identity;
using SufiChain.SufiPlatform.Application.Dtos;
using SufiChain.SufiPlatform.Application.Services;

namespace SufiChain.SufiPlatform.SufiWorks.Ticketing.Routing;

public class RoutingRuleAppService : SufiApplicationService, IRoutingRuleAppService
{
    private readonly IRoutingRuleRepository _repository;
    private readonly IOrganizationUnitRepository _organizationUnitRepository;

    public RoutingRuleAppService(
        IRoutingRuleRepository repository,
        IOrganizationUnitRepository organizationUnitRepository)
    {
        _repository = repository;
        _organizationUnitRepository = organizationUnitRepository;
    }

    [Authorize(TicketingPermissions.ManageRouting)]
    public virtual async Task<RoutingRuleDto> GetAsync(Guid id)
    {
        var rule = await _repository.GetAsync(id);
        await HelpDeskProjectAccessLookup.EnsureAsync(LazyServiceProvider, rule.ProjectId, allowUnscoped: true);
        return MapToDto(rule);
    }

    [Authorize(TicketingPermissions.ManageRouting)]
    public virtual async Task<PagedResultDto<RoutingRuleDto>> GetListAsync(GetRoutingRulesInput input)
    {
        var all = await _repository.GetListAsync();

        var filtered = all.AsEnumerable();
        if (input.TenantGlobalOnly)
        {
            filtered = filtered.Where(r => r.ProjectId == null);
        }
        else if (input.ProjectId.HasValue)
        {
            filtered = filtered.Where(r => r.ProjectId == input.ProjectId.Value);
        }
        if (input.CategoryId.HasValue) filtered = filtered.Where(r => r.CategoryId == input.CategoryId.Value);
        if (input.OrganizationUnitId.HasValue) filtered = filtered.Where(r => r.OrganizationUnitId == input.OrganizationUnitId.Value);
        if (input.IsActive.HasValue) filtered = filtered.Where(r => r.IsActive == input.IsActive.Value);
        filtered = await HelpDeskProjectAccessLookup.WhereConfiguredAsync(
            LazyServiceProvider,
            filtered,
            rule => rule.ProjectId,
            input.TenantGlobalOnly ? null : input.ProjectId);

        var paged = filtered
            .OrderBy(r => r.Order)
            .ThenBy(r => r.Name)
            .ThenBy(r => r.Id)
            .Skip(input.SkipCount).Take(input.MaxResultCount).ToList();
        var organizationUnits = await _organizationUnitRepository.GetListAsync();
        var organizationUnitNames = organizationUnits.ToDictionary(unit => unit.Id, unit => unit.DisplayName);
        return new PagedResultDto<RoutingRuleDto>(filtered.Count(), paged.Select(rule => MapToDto(rule, organizationUnitNames)).ToList());
    }

    [Authorize(TicketingPermissions.ManageRouting)]
    public virtual async Task<RoutingRuleDto> CreateAsync(CreateRoutingRuleDto input)
    {
        await HelpDeskProjectAccessLookup.EnsureAsync(LazyServiceProvider, input.ProjectId, allowUnscoped: true);
        var rule = new RoutingRule(
            GuidGenerator.Create(),
            CurrentTenant.Id,
            input.Name,
            input.OrganizationUnitId,
            input.ProjectId,
            input.CategoryId,
            input.RequiredRoleId,
            input.Order);

        await _repository.InsertAsync(rule, autoSave: true);
        return MapToDto(rule);
    }

    [Authorize(TicketingPermissions.ManageRouting)]
    public virtual async Task<RoutingRuleDto> UpdateAsync(Guid id, UpdateRoutingRuleDto input)
    {
        var rule = await _repository.GetAsync(id);
        await HelpDeskProjectAccessLookup.EnsureAsync(LazyServiceProvider, rule.ProjectId, allowUnscoped: true);
        await HelpDeskProjectAccessLookup.EnsureAsync(LazyServiceProvider, input.ProjectId, allowUnscoped: true);
        rule.SetName(input.Name);
        rule.SetTarget(input.OrganizationUnitId, input.ProjectId, input.CategoryId, input.RequiredRoleId);
        rule.SetOrder(input.Order);
        rule.SetActive(input.IsActive);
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

    protected virtual RoutingRuleDto MapToDto(
        RoutingRule rule,
        IReadOnlyDictionary<Guid, string>? organizationUnitNames = null)
    {
        return new RoutingRuleDto
        {
            Id = rule.Id,
            TenantId = rule.TenantId,
            Name = rule.Name,
            ProjectId = rule.ProjectId,
            CategoryId = rule.CategoryId,
            OrganizationUnitId = rule.OrganizationUnitId,
            OrganizationUnitName = organizationUnitNames?.GetValueOrDefault(rule.OrganizationUnitId),
            RequiredRoleId = rule.RequiredRoleId,
            Order = rule.Order,
            IsActive = rule.IsActive,
            CreationTime = rule.CreationTime,
            CreatorId = rule.CreatorId
        };
    }
}
