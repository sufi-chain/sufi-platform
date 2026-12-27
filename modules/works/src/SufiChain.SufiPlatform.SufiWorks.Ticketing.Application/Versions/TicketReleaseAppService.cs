using Microsoft.AspNetCore.Authorization;
using SufiChain.SufiPlatform.Application.Services;
using SufiChain.SufiPlatform.SufiWorks.Projects;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Permissions;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Repositories;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Tickets;
using Volo.Abp;
using Volo.Abp.Domain.Repositories;

namespace SufiChain.SufiPlatform.SufiWorks.Ticketing.Versions;

public class TicketReleaseAppService : SufiApplicationService, ITicketReleaseAppService
{
    private readonly IRepository<TicketVersion, Guid> _versions;
    private readonly IRepository<TicketComponent, Guid> _components;
    private readonly IRepository<TicketFixVersion, Guid> _fixVersions;
    private readonly IRepository<TicketComponentLink, Guid> _componentLinks;
    private readonly ITicketRepository _tickets;
    private readonly IHelpDeskProjectRepository _projects;

    public TicketReleaseAppService(
        IRepository<TicketVersion, Guid> versions,
        IRepository<TicketComponent, Guid> components,
        IRepository<TicketFixVersion, Guid> fixVersions,
        IRepository<TicketComponentLink, Guid> componentLinks,
        ITicketRepository tickets,
        IHelpDeskProjectRepository projects)
    {
        _versions = versions;
        _components = components;
        _fixVersions = fixVersions;
        _componentLinks = componentLinks;
        _tickets = tickets;
        _projects = projects;
    }

    [Authorize(TicketingPermissions.Tickets.Default)]
    public virtual async Task<List<TicketVersionDto>> GetVersionsAsync(Guid projectId)
    {
        await EnsureProjectAsync(projectId);
        var query = await _versions.GetQueryableAsync();
        var items = await AsyncExecuter.ToListAsync(query.Where(version => version.ProjectId == projectId));
        return items
            .OrderBy(version => version.ReleaseDate ?? DateTime.MaxValue)
            .ThenBy(version => version.SortOrder)
            .ThenBy(version => version.Name)
            .Select(MapVersion)
            .ToList();
    }

    [Authorize(TicketingPermissions.ManageVersions)]
    public virtual async Task<TicketVersionDto> CreateVersionAsync(SaveTicketVersionInput input)
    {
        await EnsureProjectAsync(input.ProjectId);
        await EnsureVersionNameAsync(input.ProjectId, input.Name, null);
        var version = new TicketVersion(
            GuidGenerator.Create(),
            CurrentTenant.Id,
            input.ProjectId,
            input.Name,
            input.Description,
            input.ReleaseDate,
            input.SortOrder);
        await _versions.InsertAsync(version, autoSave: true);
        return MapVersion(version);
    }

    [Authorize(TicketingPermissions.ManageVersions)]
    public virtual async Task<TicketVersionDto> UpdateVersionAsync(Guid id, SaveTicketVersionInput input)
    {
        var version = await RequireVersionAsync(id);
        if (input.ProjectId != version.ProjectId)
        {
            throw new BusinessException(TicketingErrorCodes.VersionProjectMismatch);
        }

        await EnsureVersionNameAsync(version.ProjectId, input.Name, version.Id);
        version.Rename(input.Name, input.Description);
        version.Schedule(input.ReleaseDate);
        version.Reorder(input.SortOrder);
        await _versions.UpdateAsync(version, autoSave: true);
        return MapVersion(version);
    }

    [Authorize(TicketingPermissions.ManageVersions)]
    public virtual async Task DeleteVersionAsync(Guid id)
    {
        var version = await RequireVersionAsync(id);
        var links = await _fixVersions.GetQueryableAsync();
        if (await AsyncExecuter.AnyAsync(links.Where(link => link.VersionId == version.Id)))
        {
            throw new BusinessException(TicketingErrorCodes.VersionInUse);
        }

        await _versions.DeleteAsync(version, autoSave: true);
    }

    [Authorize(TicketingPermissions.ManageVersions)]
    public virtual async Task<TicketVersionDto> ReleaseVersionAsync(Guid id)
    {
        var version = await RequireVersionAsync(id);
        version.Release(Clock.Now);
        await _versions.UpdateAsync(version, autoSave: true);
        return MapVersion(version);
    }

    [Authorize(TicketingPermissions.ManageVersions)]
    public virtual async Task<TicketVersionDto> ArchiveVersionAsync(Guid id)
    {
        var version = await RequireVersionAsync(id);
        version.Archive();
        await _versions.UpdateAsync(version, autoSave: true);
        return MapVersion(version);
    }

    [Authorize(TicketingPermissions.Tickets.Default)]
    public virtual async Task<List<TicketComponentDto>> GetComponentsAsync(Guid projectId)
    {
        await EnsureProjectAsync(projectId);
        var query = await _components.GetQueryableAsync();
        var items = await AsyncExecuter.ToListAsync(query.Where(component => component.ProjectId == projectId));
        return items.OrderBy(component => component.Name).Select(MapComponent).ToList();
    }

    [Authorize(TicketingPermissions.ManageVersions)]
    public virtual async Task<TicketComponentDto> CreateComponentAsync(SaveTicketComponentInput input)
    {
        await EnsureProjectAsync(input.ProjectId);
        await EnsureComponentNameAsync(input.ProjectId, input.Name, null);
        var component = new TicketComponent(
            GuidGenerator.Create(),
            CurrentTenant.Id,
            input.ProjectId,
            input.Name,
            input.Description,
            input.LeadUserId);
        component.SetActive(input.IsActive);
        await _components.InsertAsync(component, autoSave: true);
        return MapComponent(component);
    }

    [Authorize(TicketingPermissions.ManageVersions)]
    public virtual async Task<TicketComponentDto> UpdateComponentAsync(Guid id, SaveTicketComponentInput input)
    {
        var component = await RequireComponentAsync(id);
        if (input.ProjectId != component.ProjectId)
        {
            throw new BusinessException(TicketingErrorCodes.ComponentProjectMismatch);
        }

        await EnsureComponentNameAsync(component.ProjectId, input.Name, component.Id);
        component.Rename(input.Name, input.Description);
        component.SetLead(input.LeadUserId);
        component.SetActive(input.IsActive);
        await _components.UpdateAsync(component, autoSave: true);
        return MapComponent(component);
    }

    [Authorize(TicketingPermissions.ManageVersions)]
    public virtual async Task DeleteComponentAsync(Guid id)
    {
        var component = await RequireComponentAsync(id);
        var links = await _componentLinks.GetQueryableAsync();
        if (await AsyncExecuter.AnyAsync(links.Where(link => link.ComponentId == component.Id)))
        {
            throw new BusinessException(TicketingErrorCodes.ComponentInUse);
        }

        await _components.DeleteAsync(component, autoSave: true);
    }

    [Authorize(TicketingPermissions.Tickets.Default)]
    public virtual async Task<TicketPlanningLinksDto> GetTicketLinksAsync(Guid ticketId)
    {
        var ticket = await RequireTicketAsync(ticketId);
        return await MapLinksAsync(ticket.Id);
    }

    [Authorize(TicketingPermissions.ManageVersions)]
    public virtual async Task<TicketPlanningLinksDto> SetTicketLinksAsync(Guid ticketId, SetTicketPlanningLinksInput input)
    {
        var ticket = await RequireTicketAsync(ticketId);
        if (ticket.ProjectId is not { } projectId)
        {
            throw new BusinessException(TicketingErrorCodes.VersionProjectRequired);
        }

        var versionIds = (input.FixVersionIds ?? []).Where(id => id != Guid.Empty).Distinct().ToList();
        var componentIds = (input.ComponentIds ?? []).Where(id => id != Guid.Empty).Distinct().ToList();
        await EnsureSameProjectAsync(projectId, versionIds, componentIds);
        await ReplaceFixVersionsAsync(ticket.Id, versionIds);
        await ReplaceComponentsAsync(ticket.Id, componentIds);
        return await MapLinksAsync(ticket.Id);
    }

    [Authorize(TicketingPermissions.Tickets.Default)]
    public virtual async Task<TicketRoadmapDto> GetRoadmapAsync(Guid projectId)
    {
        await EnsureProjectAsync(projectId);
        var versions = await AsyncExecuter.ToListAsync((await _versions.GetQueryableAsync()).Where(version => version.ProjectId == projectId));
        var versionIds = versions.Select(version => version.Id).ToList();
        var links = versionIds.Count == 0
            ? new List<TicketFixVersion>()
            : await AsyncExecuter.ToListAsync((await _fixVersions.GetQueryableAsync()).Where(link => versionIds.Contains(link.VersionId)));
        var counts = links.GroupBy(link => link.VersionId).ToDictionary(group => group.Key, group => group.Count());
        var events = TicketRoadmapPlanner.Build(versions.Select(version => new RoadmapVersionInput(
            version.Id,
            version.Name,
            version.Description,
            version.ReleaseDate,
            version.ReleasedAt,
            version.State,
            version.SortOrder,
            counts.GetValueOrDefault(version.Id))));

        return new TicketRoadmapDto
        {
            ProjectId = projectId,
            CalendarUrl = TicketingConsts.CalendarModuleUrl,
            Events = events.Select(item => new TicketRoadmapEventDto
            {
                VersionId = item.VersionId,
                Name = item.Name,
                Description = item.Description,
                ReleaseDate = item.ReleaseDate,
                ReleasedAt = item.ReleasedAt,
                State = item.State,
                TicketCount = item.TicketCount,
                ReadOnly = item.ReadOnly,
                CalendarUrl = item.CalendarUrl,
                SourceType = item.SourceType,
                SourceId = item.SourceId
            }).ToList()
        };
    }

    protected virtual async Task EnsureProjectAsync(Guid projectId)
    {
        if (projectId == Guid.Empty)
        {
            throw new BusinessException(TicketingErrorCodes.VersionProjectRequired);
        }

        await HelpDeskProjectAccessLookup.EnsureAsync(LazyServiceProvider, projectId);
        if (await _projects.FindAsync(projectId) == null)
        {
            throw new BusinessException(TicketingErrorCodes.VersionProjectRequired).WithData("ProjectId", projectId);
        }
    }

    protected virtual async Task<Ticket> RequireTicketAsync(Guid ticketId)
    {
        var ticket = await _tickets.FindAsync(ticketId)
            ?? throw new BusinessException(TicketingErrorCodes.TicketNotFound).WithData("TicketId", ticketId);
        await HelpDeskProjectAccessLookup.EnsureAsync(LazyServiceProvider, ticket.ProjectId, allowUnscoped: ticket.ProjectId == null);
        return ticket;
    }

    protected virtual async Task<TicketVersion> RequireVersionAsync(Guid id)
    {
        var version = await _versions.FindAsync(id) ?? throw new BusinessException(TicketingErrorCodes.VersionNotFound);
        await EnsureProjectAsync(version.ProjectId);
        return version;
    }

    protected virtual async Task<TicketComponent> RequireComponentAsync(Guid id)
    {
        var component = await _components.FindAsync(id) ?? throw new BusinessException(TicketingErrorCodes.ComponentNotFound);
        await EnsureProjectAsync(component.ProjectId);
        return component;
    }

    protected virtual async Task EnsureVersionNameAsync(Guid projectId, string name, Guid? exceptId)
    {
        var trimmed = name?.Trim() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(trimmed))
        {
            throw new BusinessException(TicketingErrorCodes.VersionNameRequired);
        }

        var query = await _versions.GetQueryableAsync();
        if (await AsyncExecuter.AnyAsync(query.Where(version =>
                version.ProjectId == projectId && version.Name == trimmed && (exceptId == null || version.Id != exceptId))))
        {
            throw new BusinessException(TicketingErrorCodes.VersionNameTaken);
        }
    }

    protected virtual async Task EnsureComponentNameAsync(Guid projectId, string name, Guid? exceptId)
    {
        var trimmed = name?.Trim() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(trimmed))
        {
            throw new BusinessException(TicketingErrorCodes.ComponentNameRequired);
        }

        var query = await _components.GetQueryableAsync();
        if (await AsyncExecuter.AnyAsync(query.Where(component =>
                component.ProjectId == projectId && component.Name == trimmed && (exceptId == null || component.Id != exceptId))))
        {
            throw new BusinessException(TicketingErrorCodes.ComponentNameTaken);
        }
    }

    protected virtual async Task EnsureSameProjectAsync(Guid projectId, List<Guid> versionIds, List<Guid> componentIds)
    {
        if (versionIds.Count > 0)
        {
            var versions = await AsyncExecuter.ToListAsync((await _versions.GetQueryableAsync()).Where(version => versionIds.Contains(version.Id)));
            if (versions.Count != versionIds.Count || versions.Any(version => version.ProjectId != projectId))
            {
                throw new BusinessException(TicketingErrorCodes.VersionProjectMismatch);
            }
        }

        if (componentIds.Count > 0)
        {
            var components = await AsyncExecuter.ToListAsync((await _components.GetQueryableAsync()).Where(component => componentIds.Contains(component.Id)));
            if (components.Count != componentIds.Count || components.Any(component => component.ProjectId != projectId))
            {
                throw new BusinessException(TicketingErrorCodes.ComponentProjectMismatch);
            }
        }
    }

    protected virtual async Task ReplaceFixVersionsAsync(Guid ticketId, List<Guid> versionIds)
    {
        var current = await AsyncExecuter.ToListAsync((await _fixVersions.GetQueryableAsync()).Where(link => link.TicketId == ticketId));
        foreach (var link in current.Where(link => !versionIds.Contains(link.VersionId)))
        {
            await _fixVersions.DeleteAsync(link, autoSave: true);
        }

        var kept = current.Select(link => link.VersionId).ToHashSet();
        foreach (var versionId in versionIds.Where(id => !kept.Contains(id)))
        {
            await _fixVersions.InsertAsync(new TicketFixVersion(GuidGenerator.Create(), CurrentTenant.Id, ticketId, versionId), autoSave: true);
        }
    }

    protected virtual async Task ReplaceComponentsAsync(Guid ticketId, List<Guid> componentIds)
    {
        var current = await AsyncExecuter.ToListAsync((await _componentLinks.GetQueryableAsync()).Where(link => link.TicketId == ticketId));
        foreach (var link in current.Where(link => !componentIds.Contains(link.ComponentId)))
        {
            await _componentLinks.DeleteAsync(link, autoSave: true);
        }

        var kept = current.Select(link => link.ComponentId).ToHashSet();
        foreach (var componentId in componentIds.Where(id => !kept.Contains(id)))
        {
            await _componentLinks.InsertAsync(new TicketComponentLink(GuidGenerator.Create(), CurrentTenant.Id, ticketId, componentId), autoSave: true);
        }
    }

    protected virtual async Task<TicketPlanningLinksDto> MapLinksAsync(Guid ticketId)
    {
        var versions = await AsyncExecuter.ToListAsync((await _fixVersions.GetQueryableAsync()).Where(link => link.TicketId == ticketId));
        var components = await AsyncExecuter.ToListAsync((await _componentLinks.GetQueryableAsync()).Where(link => link.TicketId == ticketId));
        return new TicketPlanningLinksDto
        {
            TicketId = ticketId,
            FixVersionIds = versions.Select(link => link.VersionId).ToList(),
            ComponentIds = components.Select(link => link.ComponentId).ToList()
        };
    }

    protected virtual TicketVersionDto MapVersion(TicketVersion version) => new()
    {
        Id = version.Id,
        ProjectId = version.ProjectId,
        Name = version.Name,
        Description = version.Description,
        ReleaseDate = version.ReleaseDate,
        ReleasedAt = version.ReleasedAt,
        State = version.State,
        SortOrder = version.SortOrder
    };

    protected virtual TicketComponentDto MapComponent(TicketComponent component) => new()
    {
        Id = component.Id,
        ProjectId = component.ProjectId,
        Name = component.Name,
        Description = component.Description,
        LeadUserId = component.LeadUserId,
        IsActive = component.IsActive
    };
}
