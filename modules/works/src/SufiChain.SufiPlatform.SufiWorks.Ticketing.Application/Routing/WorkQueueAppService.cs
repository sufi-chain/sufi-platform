using Microsoft.AspNetCore.Authorization;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Permissions;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Repositories;
using SufiChain.SufiPlatform.SufiWorks.Projects;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Routing;
using SufiChain.SufiPlatform.Identity;
using SufiChain.SufiPlatform.Application.Dtos;
using SufiChain.SufiPlatform.Application.Services;

namespace SufiChain.SufiPlatform.SufiWorks.Ticketing.Routing;

public class WorkQueueAppService : SufiApplicationService, IWorkQueueAppService
{
    private readonly IWorkQueueRepository _repository;
    private readonly IOrganizationUnitRepository _organizationUnitRepository;

    public WorkQueueAppService(
        IWorkQueueRepository repository,
        IOrganizationUnitRepository organizationUnitRepository)
    {
        _repository = repository;
        _organizationUnitRepository = organizationUnitRepository;
    }

    [Authorize(TicketingPermissions.ManageRouting)]
    public virtual async Task<WorkQueueDto> GetAsync(Guid id)
    {
        var queue = await _repository.GetAsync(id);
        await HelpDeskProjectAccessLookup.EnsureAsync(LazyServiceProvider, queue.ProjectId, allowUnscoped: true);
        return MapToDto(queue);
    }

    [Authorize(TicketingPermissions.ManageRouting)]
    public virtual async Task<PagedResultDto<WorkQueueDto>> GetListAsync(GetWorkQueuesInput input)
    {
        var all = await _repository.GetListAsync();

        var filtered = all.AsEnumerable();
        if (input.OrganizationUnitId.HasValue) filtered = filtered.Where(q => q.OrganizationUnitId == input.OrganizationUnitId.Value);
        if (input.ProjectId.HasValue) filtered = filtered.Where(q => q.ProjectId == input.ProjectId.Value);
        if (input.IsActive.HasValue) filtered = filtered.Where(q => q.IsActive == input.IsActive.Value);
        filtered = await HelpDeskProjectAccessLookup.WhereConfiguredAsync(
            LazyServiceProvider,
            filtered,
            queue => queue.ProjectId,
            input.ProjectId);

        var paged = filtered.Skip(input.SkipCount).Take(input.MaxResultCount).ToList();
        var organizationUnits = await _organizationUnitRepository.GetListAsync();
        var organizationUnitNames = organizationUnits.ToDictionary(unit => unit.Id, unit => unit.DisplayName);
        return new PagedResultDto<WorkQueueDto>(filtered.Count(), paged.Select(queue => MapToDto(queue, organizationUnitNames)).ToList());
    }

    [Authorize(TicketingPermissions.ManageRouting)]
    public virtual async Task<WorkQueueDto> CreateAsync(CreateWorkQueueDto input)
    {
        await HelpDeskProjectAccessLookup.EnsureAsync(LazyServiceProvider, input.ProjectId, allowUnscoped: true);
        var queue = new WorkQueue(
            GuidGenerator.Create(),
            CurrentTenant.Id,
            input.Name,
            input.OrganizationUnitId,
            input.ProjectId,
            input.CategoryId,
            input.PriorityFilter);

        await _repository.InsertAsync(queue, autoSave: true);
        return MapToDto(queue);
    }

    [Authorize(TicketingPermissions.ManageRouting)]
    public virtual async Task<WorkQueueDto> UpdateAsync(Guid id, UpdateWorkQueueDto input)
    {
        var queue = await _repository.GetAsync(id);
        await HelpDeskProjectAccessLookup.EnsureAsync(LazyServiceProvider, queue.ProjectId, allowUnscoped: true);
        await HelpDeskProjectAccessLookup.EnsureAsync(LazyServiceProvider, input.ProjectId, allowUnscoped: true);
        queue.SetName(input.Name);
        queue.SetScope(input.OrganizationUnitId, input.ProjectId, input.CategoryId, input.PriorityFilter);
        queue.SetActive(input.IsActive);
        await _repository.UpdateAsync(queue);
        return MapToDto(queue);
    }

    [Authorize(TicketingPermissions.ManageRouting)]
    public virtual async Task DeleteAsync(Guid id)
    {
        var queue = await _repository.GetAsync(id);
        await HelpDeskProjectAccessLookup.EnsureAsync(LazyServiceProvider, queue.ProjectId, allowUnscoped: true);
        await _repository.DeleteAsync(id);
    }

    [Authorize(TicketingPermissions.ManageRouting)]
    public virtual async Task SetActiveAsync(Guid id, bool active)
    {
        var queue = await _repository.GetAsync(id);
        await HelpDeskProjectAccessLookup.EnsureAsync(LazyServiceProvider, queue.ProjectId, allowUnscoped: true);
        queue.SetActive(active);
        await _repository.UpdateAsync(queue);
    }

    protected virtual WorkQueueDto MapToDto(
        WorkQueue queue,
        IReadOnlyDictionary<Guid, string>? organizationUnitNames = null)
    {
        return new WorkQueueDto
        {
            Id = queue.Id,
            TenantId = queue.TenantId,
            Name = queue.Name,
            OrganizationUnitId = queue.OrganizationUnitId,
            OrganizationUnitName = organizationUnitNames?.GetValueOrDefault(queue.OrganizationUnitId),
            ProjectId = queue.ProjectId,
            CategoryId = queue.CategoryId,
            PriorityFilter = queue.PriorityFilter,
            IsActive = queue.IsActive,
            CreationTime = queue.CreationTime,
            CreatorId = queue.CreatorId
        };
    }
}
