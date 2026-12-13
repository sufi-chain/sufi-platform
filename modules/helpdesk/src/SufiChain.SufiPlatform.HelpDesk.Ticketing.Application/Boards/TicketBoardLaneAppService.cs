using Microsoft.AspNetCore.Authorization;
using SufiChain.SufiPlatform.Application.Services;
using SufiChain.SufiPlatform.HelpDesk.Features;
using SufiChain.SufiPlatform.HelpDesk.Projects;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.IssueTypes;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Permissions;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Repositories;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Search;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Tickets;
using SufiChain.SufiPlatform.Identity;
using SufiChain.SufiPlatform.Tags.Tags;
using Volo.Abp.Features;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Boards;

[RequiresFeature(HelpDeskFeatures.Names.Ticketing)]
public class TicketBoardLaneAppService : SufiApplicationService, ITicketBoardLaneAppService
{
    private readonly ITicketRepository _tickets;
    private readonly ITicketWorkflowRepository _workflows;
    private readonly ITicketIssueTypeRepository _issueTypes;
    private readonly ITagRepository _tags;
    private readonly ITagLinkRepository _links;
    private readonly IIdentityUserRepository _users;

    public TicketBoardLaneAppService(
        ITicketRepository tickets,
        ITicketWorkflowRepository workflows,
        ITicketIssueTypeRepository issueTypes,
        ITagRepository tags,
        ITagLinkRepository links,
        IIdentityUserRepository users)
    {
        _tickets = tickets;
        _workflows = workflows;
        _issueTypes = issueTypes;
        _tags = tags;
        _links = links;
        _users = users;
    }

    [Authorize(TicketingPermissions.Tickets.Default)]
    public virtual async Task<TicketBoardColumnResultDto> GetColumnAsync(
        GetTicketBoardColumnInput input,
        CancellationToken cancellationToken = default)
    {
        input ??= new GetTicketBoardColumnInput();
        var scope = await HelpDeskProjectAccessLookup.GetScopeAsync(LazyServiceProvider, cancellationToken);
        scope.Ensure(input.ProjectId);
        var compiled = await CompileAsync(input.SavedQuery, cancellationToken);
        if (!compiled.Success)
        {
            return Error(compiled);
        }

        var filter = input.Filter ?? new TicketBoardQuickFilter();
        var hierarchy = filter.LabelId.HasValue || filter.EpicId.HasValue
            ? await _tickets.ListHierarchyAsync(input.ProjectId, scope.RestrictToProjectIds, cancellationToken)
            : null;
        IReadOnlyCollection<Guid>? labelIds = null;
        if (filter.LabelId is Guid labelId)
        {
            labelIds = await LabelTicketIdsAsync(labelId, hierarchy, cancellationToken);
        }

        IReadOnlyCollection<Guid>? epicIds = null;
        if (filter.EpicId is Guid epicId)
        {
            epicIds = TicketBoardEpicMembership.TicketIdsInEpic(epicId, hierarchy ?? []);
        }

        var criteria = filter.Compose(
            input.WorkflowStatusId,
            input.Keyword,
            input.SavedQuery,
            CurrentUser.Id,
            UtcNow(),
            labelIds,
            epicIds);
        if (criteria.SkipColumn || criteria.Empty)
        {
            return new TicketBoardColumnResultDto
            {
                SavedQueryApplied = criteria.SavedQuery != null
            };
        }

        var take = input.MaxResultCount <= 0 ? 20 : Math.Min(input.MaxResultCount, 100);
        var skip = Math.Max(0, input.SkipCount);
        var total = await _tickets.GetCountByQueueAsync(
            workflowStatusIds: criteria.WorkflowStatusIds,
            priority: criteria.Priority,
            assigneeId: criteria.AssigneeId,
            projectId: input.ProjectId,
            keyword: criteria.Keyword,
            restrictToProjectIds: scope.RestrictToProjectIds,
            unassignedOnly: criteria.UnassignedOnly,
            issueTypeId: criteria.IssueTypeId,
            dueOnOrBefore: criteria.DueOnOrBefore,
            ticketIds: criteria.TicketIds,
            savedQuery: compiled.Filter,
            backlogOnly: input.BacklogOnly,
            sprintId: input.SprintId,
            cancellationToken: cancellationToken);
        var tickets = await _tickets.GetPagedListByQueueAsync(
            workflowStatusIds: criteria.WorkflowStatusIds,
            priority: criteria.Priority,
            assigneeId: criteria.AssigneeId,
            projectId: input.ProjectId,
            keyword: criteria.Keyword,
            sorting: "BoardRank",
            skipCount: skip,
            maxResultCount: take,
            restrictToProjectIds: scope.RestrictToProjectIds,
            unassignedOnly: criteria.UnassignedOnly,
            issueTypeId: criteria.IssueTypeId,
            dueOnOrBefore: criteria.DueOnOrBefore,
            ticketIds: criteria.TicketIds,
            savedQuery: compiled.Filter,
            backlogOnly: input.BacklogOnly,
            sprintId: input.SprintId,
            cancellationToken: cancellationToken);
        return new TicketBoardColumnResultDto
        {
            TotalCount = total,
            Items = await MapAsync(input.ProjectId, tickets, cancellationToken),
            SavedQueryApplied = criteria.SavedQuery != null
        };
    }

    [Authorize(TicketingPermissions.Tickets.Default)]
    public virtual async Task<TicketBoardSavedQueryCheckDto> CheckSavedQueryAsync(
        string? query,
        CancellationToken cancellationToken = default)
    {
        var compiled = await CompileAsync(query, cancellationToken);
        if (!compiled.Success)
        {
            var error = Error(compiled);
            return new TicketBoardSavedQueryCheckDto
            {
                QueryErrorCode = error.QueryErrorCode,
                QueryErrorMessage = error.QueryErrorMessage
            };
        }

        return new TicketBoardSavedQueryCheckDto
        {
            SavedQueryApplied = TicketBoardQuickFilter.NormalizeQuery(query) != null
        };
    }

    [Authorize(TicketingPermissions.Tickets.Default)]
    public virtual async Task<List<TicketSwimlaneSourceDto>> GetAncestorsAsync(
        Guid projectId,
        List<Guid> ticketIds,
        CancellationToken cancellationToken = default)
    {
        var scope = await HelpDeskProjectAccessLookup.GetScopeAsync(LazyServiceProvider, cancellationToken);
        scope.Ensure(projectId);
        var rows = await _tickets.ListHierarchyAsync(projectId, scope.RestrictToProjectIds, cancellationToken);
        var ancestors = TicketBoardEpicMembership.AncestorsMissingFrom(ticketIds ?? [], rows);
        var levels = await LevelsAsync(projectId, cancellationToken);
        return ancestors.Select(row => ToSource(row, levels)).ToList();
    }

    [Authorize(TicketingPermissions.Tickets.Default)]
    public virtual async Task<TicketBoardQuickFilterOptionsDto> GetQuickFilterOptionsAsync(
        Guid projectId,
        CancellationToken cancellationToken = default)
    {
        var scope = await HelpDeskProjectAccessLookup.GetScopeAsync(LazyServiceProvider, cancellationToken);
        scope.Ensure(projectId);
        var types = await _issueTypes.GetListByProjectAsync(projectId, cancellationToken);
        var levels = types.ToDictionary(type => type.Id, type => type.Level);
        var rows = await _tickets.ListHierarchyAsync(projectId, scope.RestrictToProjectIds, cancellationToken);
        var tags = await _tags.GetListByScopeAsync(TicketingConsts.TicketLabelScope, CurrentTenant.Id, cancellationToken);
        return new TicketBoardQuickFilterOptionsDto
        {
            IssueTypes = types
                .OrderBy(type => type.SortOrder)
                .ThenBy(type => type.Name, StringComparer.Ordinal)
                .Select(type => new TicketBoardIssueTypeOptionDto
                {
                    Id = type.Id,
                    Name = type.Name,
                    Level = type.Level
                })
                .ToList(),
            Epics = rows
                .Where(row => row.IssueTypeId is Guid typeId && levels.TryGetValue(typeId, out var level) && level == TicketIssueTypeLevel.Epic)
                .Select(row => new TicketBoardNamedOptionDto
                {
                    Id = row.Id,
                    Name = Title(row)
                })
                .OrderBy(option => option.Name, StringComparer.Ordinal)
                .ToList(),
            Labels = tags
                .Where(tag => string.Equals(tag.Scope, TicketingConsts.TicketLabelScope, StringComparison.Ordinal))
                .Select(tag => new TicketBoardNamedOptionDto { Id = tag.Id, Name = tag.Name })
                .Where(option => !string.IsNullOrWhiteSpace(option.Name))
                .OrderBy(option => option.Name, StringComparer.Ordinal)
                .ToList()
        };
    }

    private async Task<IReadOnlyCollection<Guid>> LabelTicketIdsAsync(
        Guid labelId,
        IReadOnlyList<TicketHierarchyRow>? hierarchy,
        CancellationToken cancellationToken)
    {
        var links = await _links.GetListByTagAsync(labelId, CurrentTenant.Id, cancellationToken);
        var ids = links
            .Where(link => link.EntityType == TicketingConsts.TicketLabelEntityType)
            .Select(link => link.EntityId)
            .ToHashSet();
        if (hierarchy == null)
        {
            return ids.ToList();
        }

        var inProject = hierarchy.Select(row => row.Id).ToHashSet();
        ids.IntersectWith(inProject);
        return ids.ToList();
    }

    private async Task<Dictionary<Guid, TicketIssueTypeLevel>> LevelsAsync(Guid projectId, CancellationToken cancellationToken)
    {
        var types = await _issueTypes.GetListByProjectAsync(projectId, cancellationToken);
        return types.ToDictionary(type => type.Id, type => type.Level);
    }

    private static TicketSwimlaneSourceDto ToSource(
        TicketHierarchyRow row,
        IReadOnlyDictionary<Guid, TicketIssueTypeLevel> levels) => new()
    {
        TicketId = row.Id,
        IssueTypeId = row.IssueTypeId,
        Level = row.IssueTypeId is Guid typeId && levels.TryGetValue(typeId, out var level) ? level : null,
        ParentTicketId = row.ParentTicketId,
        AssigneeId = row.AssigneeId,
        Priority = row.Priority,
        Title = Title(row),
        Number = row.Number
    };

    private static string Title(TicketHierarchyRow row)
    {
        if (string.IsNullOrWhiteSpace(row.Subject))
        {
            return row.Number;
        }

        return string.IsNullOrWhiteSpace(row.Number) ? row.Subject : $"{row.Number} {row.Subject}";
    }

    private async Task<List<TicketListDto>> MapAsync(Guid projectId, List<Ticket> tickets, CancellationToken cancellationToken)
    {
        var types = await _issueTypes.GetListByProjectAsync(projectId, cancellationToken);
        var typeNames = types.ToDictionary(type => type.Id, type => type.Name);
        var names = await AssigneeNamesAsync(tickets, cancellationToken);
        return tickets.Select(ticket =>
        {
            var dto = new TicketListDto
            {
                Id = ticket.Id,
                Number = ticket.Number,
                Subject = ticket.Subject,
                Priority = ticket.Priority,
                WorkflowStatusId = ticket.WorkflowStatusId,
                AssignedAgentId = ticket.AssignedAgentId,
                IssueTypeId = ticket.IssueTypeId,
                ParentTicketId = ticket.ParentTicketId,
                ProjectId = ticket.ProjectId
            };
            if (ticket.AssignedAgentId is Guid agentId && names.TryGetValue(agentId, out var name))
            {
                dto.AssignedAgentName = name;
            }

            if (ticket.IssueTypeId is Guid issueTypeId && typeNames.TryGetValue(issueTypeId, out var issueType))
            {
                dto.IssueTypeName = issueType;
            }

            return dto;
        }).ToList();
    }

    private async Task<Dictionary<Guid, string>> AssigneeNamesAsync(IEnumerable<Ticket> tickets, CancellationToken cancellationToken)
    {
        var ids = tickets.Where(ticket => ticket.AssignedAgentId.HasValue).Select(ticket => ticket.AssignedAgentId!.Value).Distinct().ToList();
        if (ids.Count == 0)
        {
            return [];
        }

        var users = await _users.GetListByIdsAsync(ids, includeDetails: false, cancellationToken);
        return users.ToDictionary(user => user.Id, user =>
        {
            var name = $"{user.Name} {user.Surname}".Trim();
            return string.IsNullOrWhiteSpace(name) ? user.UserName : name;
        });
    }

    private async Task<TicketJqlCompilation> CompileAsync(string? query, CancellationToken cancellationToken)
    {
        if (TicketBoardQuickFilter.NormalizeQuery(query) == null)
        {
            return new TicketJqlCompilation(null, [], []);
        }

        var context = new TicketJqlBindContext
        {
            CurrentUserId = CurrentUser.Id,
            UtcNow = UtcNow(),
            StatusIdsByName = await StatusMapAsync(cancellationToken)
        };
        var customFields = LazyServiceProvider.LazyGetService<ITicketJqlCustomFieldIndex>();
        return await TicketJqlCompiler.CompileAsync(query, context, customFields, cancellationToken);
    }

    private async Task<Dictionary<string, IReadOnlyList<Guid>>> StatusMapAsync(CancellationToken cancellationToken)
    {
        var workflows = await _workflows.GetListWithDetailsAsync(cancellationToken);
        var map = new Dictionary<string, List<Guid>>(StringComparer.OrdinalIgnoreCase);
        foreach (var status in workflows.SelectMany(workflow => workflow.Statuses))
        {
            Add(map, status.Key, status.Id);
            Add(map, status.Name.Fa, status.Id);
            Add(map, status.Name.En, status.Id);
            Add(map, status.Name.Ar, status.Id);
            Add(map, status.Name.Es, status.Id);
        }

        return map.ToDictionary(pair => pair.Key, pair => (IReadOnlyList<Guid>)pair.Value, StringComparer.OrdinalIgnoreCase);
    }

    private static void Add(Dictionary<string, List<Guid>> map, string? name, Guid id)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return;
        }

        if (!map.TryGetValue(name, out var ids))
        {
            ids = [];
            map[name] = ids;
        }

        if (!ids.Contains(id))
        {
            ids.Add(id);
        }
    }

    private TicketBoardColumnResultDto Error(TicketJqlCompilation compiled)
    {
        var diagnostic = compiled.Errors[0];
        var message = diagnostic.Arguments.Length == 0
            ? L[diagnostic.Code].ToString()
            : L[diagnostic.Code, diagnostic.Arguments].ToString();
        return new TicketBoardColumnResultDto
        {
            QueryErrorCode = diagnostic.Code,
            QueryErrorMessage = message
        };
    }

    private DateTime UtcNow()
    {
        var now = Clock.Now;
        return now.Kind == DateTimeKind.Utc ? now : now.ToUniversalTime();
    }
}
