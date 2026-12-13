using Microsoft.AspNetCore.Authorization;
using SufiChain.SufiPlatform.Application.Services;
using SufiChain.SufiPlatform.HelpDesk.Features;
using SufiChain.SufiPlatform.HelpDesk.Projects;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Permissions;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Repositories;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Tickets;
using Volo.Abp;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Features;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Links;

[RequiresFeature(HelpDeskFeatures.Names.Ticketing)]
[Authorize(TicketingPermissions.Tickets.Default)]
public class TicketIssueLinkAppService : SufiApplicationService, ITicketIssueLinkAppService
{
    private readonly ITicketIssueLinkRepository _links;
    private readonly ITicketIssueLinkTypeRepository _types;
    private readonly ITicketRepository _tickets;
    private readonly TicketIssueLinkTypeSeeder _seeder;

    public TicketIssueLinkAppService(
        ITicketIssueLinkRepository links,
        ITicketIssueLinkTypeRepository types,
        ITicketRepository tickets,
        TicketIssueLinkTypeSeeder seeder)
    {
        _links = links;
        _types = types;
        _tickets = tickets;
        _seeder = seeder;
    }

    public virtual async Task<List<TicketIssueLinkDto>> GetListAsync(Guid ticketId)
    {
        var ticket = await RequireTicketAsync(ticketId, includeDetails: false);
        var scope = await HelpDeskProjectAccessLookup.GetScopeAsync(LazyServiceProvider);
        scope.Ensure(ticket.ProjectId);
        return await MapVisibleAsync(ticketId, scope);
    }

    public virtual async Task<List<TicketIssueLinkTypeDto>> GetTypesAsync()
    {
        await _seeder.EnsureAsync(CurrentTenant.Id);
        var types = await _types.GetListOrderedAsync();
        return types.Select(MapType).ToList();
    }

    public virtual async Task<List<TicketIssueLinkCandidateDto>> SearchAsync(SearchTicketIssueLinksInput input)
    {
        var ticket = await RequireTicketAsync(input.TicketId, includeDetails: false);
        var scope = await HelpDeskProjectAccessLookup.GetScopeAsync(LazyServiceProvider);
        scope.Ensure(ticket.ProjectId);
        var query = TrimQuery(input.Query);
        var matches = await _tickets.GetPagedListByQueueAsync(
            keyword: query,
            sorting: "CreationTime DESC",
            skipCount: 0,
            maxResultCount: 20,
            restrictToProjectIds: scope.RestrictToProjectIds);
        return TicketIssueLinkAccess.VisibleCandidates(matches, scope, ticket.Id)
            .Select(item => new TicketIssueLinkCandidateDto
            {
                Id = item.Id,
                Number = item.Number,
                Subject = item.Subject
            })
            .ToList();
    }

    [Authorize(TicketingPermissions.Tickets.Update)]
    public virtual async Task<List<TicketIssueLinkDto>> AddAsync(AddTicketIssueLinkInput input)
    {
        await _seeder.EnsureAsync(CurrentTenant.Id);
        var current = await RequireTicketAsync(input.TicketId, includeDetails: true);
        var other = await RequireTicketAsync(input.OtherTicketId, includeDetails: true);
        var scope = await HelpDeskProjectAccessLookup.GetScopeAsync(LazyServiceProvider);
        TicketIssueLinkAccess.EnsureBoth(scope, current.ProjectId, other.ProjectId);

        var type = await _types.FindAsync(input.LinkTypeId)
            ?? throw new BusinessException(TicketingErrorCodes.IssueLinkTypeNotFound).WithData("LinkTypeId", input.LinkTypeId);
        var (sourceId, targetId) = TicketIssueLinkRules.Orient(current.Id, other.Id, input.Direction);
        var between = await _links.GetListBetweenAsync(current.Id, other.Id);
        TicketIssueLinkRules.EnsureNotDuplicate(between, type.Id, sourceId, targetId, type.IsSymmetric);

        var source = sourceId == current.Id ? current : other;
        var target = targetId == other.Id ? other : current;
        await _links.InsertAsync(
            new TicketIssueLink(GuidGenerator.Create(), CurrentTenant.Id, type.Id, source.Id, target.Id),
            autoSave: true);
        var occurredAt = Clock.Now;
        TicketIssueLinkHistory.Record(source, target, type, TicketIssueLinkDirection.Outward, TicketEventType.IssueLinked, occurredAt, CurrentUser.Id);
        TicketIssueLinkHistory.Record(target, source, type, TicketIssueLinkDirection.Inward, TicketEventType.IssueLinked, occurredAt, CurrentUser.Id);
        await _tickets.UpdateAsync(source, autoSave: true);
        await _tickets.UpdateAsync(target, autoSave: true);
        return await MapVisibleAsync(current.Id, scope);
    }

    [Authorize(TicketingPermissions.Tickets.Update)]
    public virtual async Task<List<TicketIssueLinkDto>> RemoveAsync(Guid linkId)
    {
        var link = await _links.FindAsync(linkId)
            ?? throw new BusinessException(TicketingErrorCodes.IssueLinkNotFound).WithData("LinkId", linkId);
        var source = await RequireTicketAsync(link.SourceTicketId, includeDetails: true);
        var target = await RequireTicketAsync(link.TargetTicketId, includeDetails: true);
        var scope = await HelpDeskProjectAccessLookup.GetScopeAsync(LazyServiceProvider);
        TicketIssueLinkAccess.EnsureBoth(scope, source.ProjectId, target.ProjectId);
        var type = await _types.FindAsync(link.LinkTypeId)
            ?? throw new BusinessException(TicketingErrorCodes.IssueLinkTypeNotFound).WithData("LinkTypeId", link.LinkTypeId);

        await _links.DeleteAsync(link, autoSave: true);
        var occurredAt = Clock.Now;
        TicketIssueLinkHistory.Record(source, target, type, TicketIssueLinkDirection.Outward, TicketEventType.IssueUnlinked, occurredAt, CurrentUser.Id);
        TicketIssueLinkHistory.Record(target, source, type, TicketIssueLinkDirection.Inward, TicketEventType.IssueUnlinked, occurredAt, CurrentUser.Id);
        await _tickets.UpdateAsync(source, autoSave: true);
        await _tickets.UpdateAsync(target, autoSave: true);
        return await MapVisibleAsync(source.Id, scope);
    }

    [Authorize(TicketingPermissions.ManageIssueTypes)]
    public virtual async Task<TicketIssueLinkTypeDto> CreateTypeAsync(CreateTicketIssueLinkTypeInput input)
    {
        var key = TicketIssueLinkType.NormalizeKey(input.Key);
        if (await _types.FindByKeyAsync(key) != null)
        {
            throw new BusinessException(TicketingErrorCodes.IssueLinkTypeKeyTaken).WithData("Key", key);
        }

        var created = new TicketIssueLinkType(
            GuidGenerator.Create(),
            CurrentTenant.Id,
            key,
            input.OutwardName,
            input.InwardName,
            isSystem: false,
            input.IsSymmetric);
        await _types.InsertAsync(created, autoSave: true);
        return MapType(created);
    }

    [Authorize(TicketingPermissions.ManageIssueTypes)]
    public virtual async Task DeleteTypeAsync(Guid id)
    {
        var type = await _types.FindAsync(id)
            ?? throw new BusinessException(TicketingErrorCodes.IssueLinkTypeNotFound).WithData("LinkTypeId", id);
        if (type.IsSystem)
        {
            throw new BusinessException(TicketingErrorCodes.IssueLinkTypeSystem).WithData("Key", type.Key);
        }

        if (await _links.AnyAsync(link => link.LinkTypeId == id))
        {
            throw new BusinessException(TicketingErrorCodes.IssueLinkTypeInUse).WithData("LinkTypeId", id);
        }

        await _types.DeleteAsync(type, autoSave: true);
    }

    protected virtual async Task<Ticket> RequireTicketAsync(Guid ticketId, bool includeDetails)
    {
        return await _tickets.FindAsync(ticketId, includeDetails: includeDetails)
            ?? throw new BusinessException(TicketingErrorCodes.TicketNotFound).WithData("TicketId", ticketId);
    }

    protected virtual async Task<List<TicketIssueLinkDto>> MapVisibleAsync(Guid ticketId, HelpDeskProjectAccessScope scope)
    {
        var links = await _links.GetListByTicketAsync(ticketId);
        if (links.Count == 0)
        {
            return [];
        }

        var typeIds = links.Select(link => link.LinkTypeId).Distinct().ToList();
        var types = await _types.GetListAsync(type => typeIds.Contains(type.Id));
        var typeById = types.ToDictionary(type => type.Id);
        var otherIds = links.Select(link => link.OtherTicketId(ticketId)).Distinct().ToList();
        var others = await _tickets.GetListAsync(ticket => otherIds.Contains(ticket.Id));
        var otherById = others.ToDictionary(ticket => ticket.Id);
        var result = new List<TicketIssueLinkDto>();
        foreach (var link in links)
        {
            var otherId = link.OtherTicketId(ticketId);
            if (!otherById.TryGetValue(otherId, out var other) || !scope.Allows(other.ProjectId))
            {
                continue;
            }

            if (!typeById.TryGetValue(link.LinkTypeId, out var type))
            {
                continue;
            }

            result.Add(new TicketIssueLinkDto
            {
                Id = link.Id,
                LinkTypeId = type.Id,
                LinkTypeKey = type.Key,
                OutwardName = type.OutwardName,
                InwardName = type.InwardName,
                IsSymmetric = type.IsSymmetric,
                Direction = link.DirectionFrom(ticketId),
                OtherTicketId = other.Id,
                OtherTicketNumber = other.Number,
                OtherTicketSubject = other.Subject
            });
        }

        return result
            .OrderBy(item => item.LinkTypeKey, StringComparer.Ordinal)
            .ThenBy(item => item.OtherTicketNumber, StringComparer.Ordinal)
            .ToList();
    }

    protected virtual TicketIssueLinkTypeDto MapType(TicketIssueLinkType type) => new()
    {
        Id = type.Id,
        Key = type.Key,
        OutwardName = type.OutwardName,
        InwardName = type.InwardName,
        IsSystem = type.IsSystem,
        IsSymmetric = type.IsSymmetric
    };

    private static string? TrimQuery(string? query)
    {
        if (string.IsNullOrWhiteSpace(query))
        {
            return null;
        }

        var trimmed = query.Trim();
        return trimmed.Length <= TicketingConsts.MaxSubjectLength
            ? trimmed
            : trimmed[..TicketingConsts.MaxSubjectLength];
    }
}
