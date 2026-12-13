using Microsoft.AspNetCore.Authorization;
using SufiChain.SufiPlatform.Application.Services;
using SufiChain.SufiPlatform.HelpDesk.Features;
using SufiChain.SufiPlatform.HelpDesk.Projects;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Collaboration;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Permissions;
using Volo.Abp;
using Volo.Abp.Authorization;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Features;
using Volo.Abp.Users;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Collaboration;

[RequiresFeature(HelpDeskFeatures.Names.Ticketing)]
[Authorize(TicketingPermissions.Tickets.Default)]
public class TicketSavedFilterAppService : SufiApplicationService, ITicketSavedFilterAppService
{
    private readonly IRepository<TicketSavedFilter, Guid> _filters;

    public TicketSavedFilterAppService(IRepository<TicketSavedFilter, Guid> filters)
    {
        _filters = filters;
    }

    public virtual async Task<List<TicketSavedFilterDto>> GetListAsync()
    {
        var userId = CurrentUser.GetId();
        var query = await _filters.GetQueryableAsync();
        var rows = await AsyncExecuter.ToListAsync(query.Where(filter => filter.OwnerUserId == userId || filter.IsShared));
        var visible = await HelpDeskProjectAccessLookup.WhereConfiguredAsync(LazyServiceProvider, rows, filter => filter.ProjectId);
        return visible
            .Where(filter => filter.CanRead(userId))
            .OrderBy(filter => filter.Name, StringComparer.CurrentCultureIgnoreCase)
            .Select(filter => Map(filter, userId))
            .ToList();
    }

    public virtual async Task<TicketSavedFilterDto> CreateAsync(SaveTicketSavedFilterInput input)
    {
        await EnsureShareAsync(input.IsShared);
        await HelpDeskProjectAccessLookup.EnsureAsync(LazyServiceProvider, input.ProjectId, allowUnscoped: input.ProjectId == null);
        var filter = new TicketSavedFilter(GuidGenerator.Create(), CurrentTenant.Id, CurrentUser.GetId(), RequireName(input.Name));
        Apply(filter, input);
        await _filters.InsertAsync(filter, autoSave: true);
        return Map(filter, CurrentUser.GetId());
    }

    public virtual async Task<TicketSavedFilterDto> UpdateAsync(Guid id, SaveTicketSavedFilterInput input)
    {
        var filter = await RequireEditableAsync(id);
        if (input.IsShared && !filter.IsShared)
        {
            await EnsureShareAsync(true);
        }

        await HelpDeskProjectAccessLookup.EnsureAsync(LazyServiceProvider, input.ProjectId, allowUnscoped: input.ProjectId == null);
        filter.Rename(RequireName(input.Name));
        Apply(filter, input);
        await _filters.UpdateAsync(filter, autoSave: true);
        return Map(filter, CurrentUser.GetId());
    }

    public virtual async Task DeleteAsync(Guid id)
    {
        var filter = await RequireEditableAsync(id);
        await _filters.DeleteAsync(filter, autoSave: true);
    }

    private async Task<TicketSavedFilter> RequireEditableAsync(Guid id)
    {
        var filter = await _filters.FindAsync(id)
            ?? throw new BusinessException(TicketingErrorCodes.SavedFilterNotFound).WithData("FilterId", id);
        if (!filter.CanChange(CurrentUser.GetId()))
        {
            throw new AbpAuthorizationException(TicketingPermissions.Tickets.Update);
        }

        await HelpDeskProjectAccessLookup.EnsureAsync(LazyServiceProvider, filter.ProjectId, allowUnscoped: filter.ProjectId == null);
        return filter;
    }

    private async Task EnsureShareAsync(bool isShared)
    {
        if (!isShared)
        {
            return;
        }

        if (!await AuthorizationService.IsGrantedAsync(TicketingPermissions.ShareSavedFilters))
        {
            throw new AbpAuthorizationException(TicketingPermissions.ShareSavedFilters);
        }
    }

    private static string RequireName(string? name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new BusinessException(TicketingErrorCodes.SavedFilterNameRequired);
        }

        return name.Trim();
    }

    private static void Apply(TicketSavedFilter filter, SaveTicketSavedFilterInput input)
    {
        filter.SetSharing(input.IsShared);
        filter.SetProject(input.ProjectId);
        filter.SetQuery(input.Query);
        filter.SetCriteria(
            input.WorkflowStatusId,
            input.Priority,
            input.OrganizationUnitId,
            input.WorkQueueId,
            input.AssigneeId,
            input.NoProjectOnly,
            input.SlaStatus,
            input.UnassignedOnly,
            input.WithoutSla,
            input.RequireSlaDue,
            input.Keyword,
            input.Number);
    }

    private static TicketSavedFilterDto Map(TicketSavedFilter filter, Guid userId) => new()
    {
        Id = filter.Id,
        Name = filter.Name,
        IsShared = filter.IsShared,
        IsOwner = filter.OwnerUserId == userId,
        Query = filter.Query,
        ProjectId = filter.ProjectId,
        WorkflowStatusId = filter.WorkflowStatusId,
        Priority = filter.Priority,
        OrganizationUnitId = filter.OrganizationUnitId,
        WorkQueueId = filter.WorkQueueId,
        AssigneeId = filter.AssigneeId,
        NoProjectOnly = filter.NoProjectOnly,
        SlaStatus = filter.SlaStatus,
        UnassignedOnly = filter.UnassignedOnly,
        WithoutSla = filter.WithoutSla,
        RequireSlaDue = filter.RequireSlaDue,
        Keyword = filter.Keyword,
        Number = filter.Number
    };
}
