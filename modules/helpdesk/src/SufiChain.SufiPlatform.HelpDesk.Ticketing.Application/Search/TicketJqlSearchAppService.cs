using System.Globalization;
using Microsoft.AspNetCore.Authorization;
using SufiChain.SufiPlatform.Application.Services;
using SufiChain.SufiPlatform.HelpDesk.Features;
using SufiChain.SufiPlatform.HelpDesk.Projects;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Permissions;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Repositories;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Tickets;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Workflows;
using SufiChain.SufiPlatform.Identity;
using Volo.Abp.Features;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Search;

[RequiresFeature(HelpDeskFeatures.Names.Ticketing)]
public class TicketJqlSearchAppService : SufiApplicationService, ITicketJqlSearchAppService
{
    private readonly ITicketRepository _tickets;
    private readonly ITicketWorkflowRepository _workflows;
    private readonly IIdentityUserRepository _users;

    public TicketJqlSearchAppService(
        ITicketRepository tickets,
        ITicketWorkflowRepository workflows,
        IIdentityUserRepository users)
    {
        _tickets = tickets;
        _workflows = workflows;
        _users = users;
    }

    [Authorize(TicketingPermissions.Tickets.Default)]
    public virtual async Task<TicketJqlSearchResultDto> SearchAsync(TicketJqlSearchInput input)
    {
        input ??= new TicketJqlSearchInput();
        var compiled = await CompileAsync(input.Query);
        if (!compiled.Success)
        {
            return Errors(compiled);
        }

        var scope = await HelpDeskProjectAccessLookup.GetScopeAsync(LazyServiceProvider);
        var restrict = scope.RestrictToProjectIds;
        var total = await _tickets.CountByJqlAsync(compiled.Filter, restrict);
        var tickets = await _tickets.SearchByJqlAsync(
            compiled.Filter,
            compiled.Order,
            input.SkipCount,
            input.MaxResultCount,
            restrict);
        var items = await MapAsync(tickets);
        return new TicketJqlSearchResultDto
        {
            TotalCount = total,
            Items = items
        };
    }

    [Authorize(TicketingPermissions.Tickets.Default)]
    public virtual async Task<TicketJqlSearchResultDto> ValidateAsync(TicketJqlSearchInput input)
    {
        var compiled = await CompileAsync(input?.Query);
        return compiled.Success
            ? new TicketJqlSearchResultDto()
            : Errors(compiled);
    }

    [Authorize(TicketingPermissions.Tickets.Default)]
    public virtual async Task<List<TicketJqlSuggestionDto>> SuggestAsync(TicketJqlSuggestInput input)
    {
        input ??= new TicketJqlSuggestInput();
        var names = await StatusNamesAsync();
        var issueTypes = await TicketJqlPlanningScope.IssueTypeNamesAsync(LazyServiceProvider);
        var sprints = await TicketJqlPlanningScope.SprintNamesAsync(LazyServiceProvider);
        var linkTypes = await TicketJqlPlanningScope.IssueLinkTypeNamesAsync(LazyServiceProvider);
        return TicketJqlSuggester.Suggest(input.Text, input.Caret, names, issueTypes, sprints, linkTypes)
            .Select(item => new TicketJqlSuggestionDto
            {
                Insert = item.Insert,
                ReplaceFrom = item.ReplaceFrom,
                ReplaceTo = item.ReplaceTo,
                Kind = item.Kind
            })
            .ToList();
    }

    protected virtual async Task<TicketJqlCompilation> CompileAsync(string? query)
    {
        var context = new TicketJqlBindContext
        {
            CurrentUserId = CurrentUser.Id,
            UtcNow = Clock.Now.Kind == DateTimeKind.Utc ? Clock.Now : Clock.Now.ToUniversalTime(),
            StatusIdsByName = await StatusMapAsync()
        };
        context = await TicketJqlPlanningScope.EnrichAsync(context, query, _tickets, LazyServiceProvider, AsyncExecuter);
        var customFields = LazyServiceProvider.LazyGetService<ITicketJqlCustomFieldIndex>();
        return await TicketJqlCompiler.CompileAsync(query, context, customFields);
    }

    private TicketJqlSearchResultDto Errors(TicketJqlCompilation compiled) => new()
    {
        Errors = compiled.Errors.Select(diagnostic => new TicketJqlDiagnosticDto
        {
            Code = diagnostic.Code,
            Position = diagnostic.Position,
            Message = diagnostic.Arguments.Length == 0
                ? L[diagnostic.Code].ToString()
                : L[diagnostic.Code, diagnostic.Arguments].ToString()
        }).ToList()
    };

    private async Task<Dictionary<string, IReadOnlyList<Guid>>> StatusMapAsync()
    {
        var workflows = await _workflows.GetListWithDetailsAsync();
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

    private async Task<List<string>> StatusNamesAsync()
    {
        var map = await StatusMapAsync();
        return map.Keys.OrderBy(name => name, StringComparer.OrdinalIgnoreCase).ToList();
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

    private async Task<List<TicketListDto>> MapAsync(List<Ticket> tickets)
    {
        var statuses = await LoadStatusesAsync(tickets);
        var names = await AssigneeNamesAsync(tickets);
        var projects = await ProjectNamesAsync(tickets);
        return tickets.Select(ticket =>
        {
            var dto = new TicketListDto
            {
                Id = ticket.Id,
                Number = ticket.Number,
                Subject = ticket.Subject,
                Priority = ticket.Priority,
                OrganizationUnitId = ticket.OrganizationUnitId,
                WorkQueueId = ticket.WorkQueueId,
                AssignedAgentId = ticket.AssignedAgentId,
                RequesterUserId = ticket.RequesterUserId,
                SlaStatus = ticket.SlaStatus,
                ResponseDueAt = ticket.ResponseDueAt,
                ResolutionDueAt = ticket.ResolutionDueAt,
                CreationTime = ticket.CreationTime,
                PaymentState = ticket.ReadPaymentState(),
                ProjectId = ticket.ProjectId
            };
            if (ticket.AssignedAgentId is Guid agentId && names.TryGetValue(agentId, out var agent))
            {
                dto.AssignedAgentName = agent;
            }

            ApplyStatus(ticket, statuses, dto);
            ApplyProject(dto, ticket, projects);
            return dto;
        }).ToList();
    }

    private async Task<Dictionary<Guid, TicketWorkflowStatus>> LoadStatusesAsync(IEnumerable<Ticket> tickets)
    {
        var ids = tickets.Select(ticket => ticket.WorkflowStatusId).Distinct().ToList();
        if (ids.Count == 0)
        {
            return [];
        }

        var found = await _workflows.GetStatusesByIdsAsync(ids);
        return found.ToDictionary(status => status.Id);
    }

    private async Task<Dictionary<Guid, string>> AssigneeNamesAsync(IEnumerable<Ticket> tickets)
    {
        var ids = tickets.Where(ticket => ticket.AssignedAgentId.HasValue).Select(ticket => ticket.AssignedAgentId!.Value).Distinct().ToList();
        if (ids.Count == 0)
        {
            return [];
        }

        var users = await _users.GetListByIdsAsync(ids);
        return users.ToDictionary(user => user.Id, user =>
        {
            var name = $"{user.Name} {user.Surname}".Trim();
            return string.IsNullOrWhiteSpace(name) ? user.UserName : name;
        });
    }

    private async Task<Dictionary<Guid, string>> ProjectNamesAsync(IEnumerable<Ticket> tickets)
    {
        var ids = tickets.Where(ticket => ticket.ProjectId.HasValue && ticket.ProjectId != Guid.Empty).Select(ticket => ticket.ProjectId!.Value).Distinct().ToList();
        if (ids.Count == 0)
        {
            return [];
        }

        var projects = LazyServiceProvider.LazyGetRequiredService<IHelpDeskProjectRepository>();
        var found = await projects.GetListAsync(project => ids.Contains(project.Id));
        return found.ToDictionary(project => project.Id, project => project.Name);
    }

    private void ApplyStatus(Ticket ticket, IReadOnlyDictionary<Guid, TicketWorkflowStatus> statuses, TicketListDto dto)
    {
        if (!statuses.TryGetValue(ticket.WorkflowStatusId, out var status))
        {
            dto.WorkflowStatusId = ticket.WorkflowStatusId;
            return;
        }

        dto.WorkflowStatusId = ticket.WorkflowStatusId;
        dto.WorkflowStatusName = status.Name.Resolve(CultureInfo.CurrentUICulture.Name, "en", key => L[key].ToString());
        dto.WorkflowStatusColor = status.Color;
        dto.PortalLabel = status.PortalLabel.Resolve(CultureInfo.CurrentUICulture.Name, "en", key => L[key].ToString());
        dto.PausesSla = status.PausesSla;
        dto.StopsSla = status.StopsSla;
        dto.IsFinal = status.IsFinal;
        dto.IsCancelled = status.IsCancelled;
        dto.IsWaiting = status.PausesSla;
        dto.IsTerminal = status.IsFinal || status.IsCancelled;
    }

    private static void ApplyProject(TicketListDto dto, Ticket ticket, IReadOnlyDictionary<Guid, string> names)
    {
        if (ticket.ProjectId is not Guid projectId || projectId == Guid.Empty)
        {
            return;
        }

        if (names.TryGetValue(projectId, out var name) && !string.IsNullOrWhiteSpace(name))
        {
            dto.ProjectName = name;
            return;
        }

        dto.ProjectMissing = true;
    }
}
