using Microsoft.AspNetCore.Authorization;
using SufiChain.SufiPlatform.Application.Services;
using SufiChain.SufiPlatform.HelpDesk.Features;
using SufiChain.SufiPlatform.HelpDesk.Projects;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Boards;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Permissions;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Repositories;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Sprints;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Tickets;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Workflows;
using Volo.Abp;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Features;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Sprints;

[RequiresFeature(HelpDeskFeatures.Names.Ticketing)]
public class TicketSprintBoardAppService : SufiApplicationService, ITicketSprintBoardAppService
{
    private readonly ITicketBoardRepository _boards;
    private readonly IRepository<TicketSprint, Guid> _sprints;
    private readonly ITicketRepository _tickets;
    private readonly ITicketWorkflowRepository _workflows;
    private readonly IEnumerable<ITicketSprintBoardHook> _hooks;

    public TicketSprintBoardAppService(
        ITicketBoardRepository boards,
        IRepository<TicketSprint, Guid> sprints,
        ITicketRepository tickets,
        ITicketWorkflowRepository workflows,
        IEnumerable<ITicketSprintBoardHook> hooks)
    {
        _boards = boards;
        _sprints = sprints;
        _tickets = tickets;
        _workflows = workflows;
        _hooks = hooks;
    }

    [Authorize(TicketingPermissions.Tickets.Default)]
    public virtual async Task<TicketSprintBoardHeaderDto> GetHeaderAsync(GetTicketSprintBoardHeaderInput input)
    {
        var board = await _boards.GetAsync(input.BoardId);
        await HelpDeskProjectAccessLookup.EnsureAsync(LazyServiceProvider, board.ProjectId);
        var hook = TicketSprintBoardHook.ForBoard(_hooks);
        if (board.Kind != TicketBoardKind.Scrum)
        {
            return Map(board.ProjectId, hook.Resolve(new TicketSprintBoardRequest
            {
                Kind = board.Kind,
                Selection = input.Selection
            }));
        }

        var sprints = await AsyncExecuter.ToListAsync(
            (await _sprints.GetQueryableAsync()).Where(sprint => sprint.ProjectId == board.ProjectId));
        var snapshots = sprints.Select(MapSprint).ToList();
        var preview = hook.Resolve(new TicketSprintBoardRequest
        {
            Kind = TicketBoardKind.Scrum,
            Selection = input.Selection,
            Sprints = snapshots
        });
        var cards = await LoadCardsAsync(board.ProjectId, preview);
        var scope = hook.Resolve(new TicketSprintBoardRequest
        {
            Kind = TicketBoardKind.Scrum,
            Selection = preview.Selection,
            Sprints = snapshots,
            Cards = cards
        });
        return Map(board.ProjectId, scope);
    }

    private async Task<List<TicketSprintBoardCard>> LoadCardsAsync(Guid projectId, TicketSprintBoardScope scope)
    {
        if (!scope.Applies)
        {
            return [];
        }

        var query = (await _tickets.GetQueryableAsync()).Where(ticket => ticket.ProjectId == projectId);
        query = scope.Backlog
            ? query.Where(ticket => ticket.SprintId == null)
            : query.Where(ticket => ticket.SprintId == scope.SprintId);
        var tickets = await AsyncExecuter.ToListAsync(query);
        await BindAsync(tickets);
        return tickets.Select(ticket =>
        {
            var status = ticket.TryGetBoundStatus();
            return new TicketSprintBoardCard
            {
                SprintId = ticket.SprintId,
                StoryPoints = ticket.StoryPoints ?? 0m,
                IsDone = status is { IsFinal: true, IsCancelled: false },
                IsCancelled = status?.IsCancelled ?? false
            };
        }).ToList();
    }

    private async Task BindAsync(IReadOnlyCollection<Ticket> tickets)
    {
        var missing = tickets.Where(ticket => ticket.TryGetBoundStatus() == null).Select(ticket => ticket.WorkflowStatusId).Distinct().ToList();
        if (missing.Count == 0)
        {
            return;
        }

        var statuses = await _workflows.GetStatusesByIdsAsync(missing);
        var byId = statuses.ToDictionary(status => status.Id);
        foreach (var ticket in tickets)
        {
            if (ticket.TryGetBoundStatus() != null)
            {
                continue;
            }

            if (!byId.TryGetValue(ticket.WorkflowStatusId, out var status))
            {
                throw new BusinessException(TicketingErrorCodes.WorkflowStatusNotFound)
                    .WithData("StatusId", ticket.WorkflowStatusId);
            }

            ticket.BindStatus(status);
        }
    }

    private static TicketSprintBoardSprint MapSprint(TicketSprint sprint) => new()
    {
        Id = sprint.Id,
        Name = sprint.Name,
        Goal = sprint.Goal,
        StartOn = sprint.StartOn,
        EndOn = sprint.EndOn,
        State = sprint.State
    };

    private static TicketSprintBoardHeaderDto Map(Guid projectId, TicketSprintBoardScope scope) => new()
    {
        Applies = scope.Applies,
        ProjectId = projectId,
        Backlog = scope.Backlog,
        SprintId = scope.SprintId,
        Selection = scope.Selection,
        Name = scope.Name,
        Goal = scope.Goal,
        StartOn = scope.StartOn,
        EndOn = scope.EndOn,
        State = scope.State,
        ProgressPercent = scope.ProgressPercent,
        CanStart = scope.CanStart,
        CanComplete = scope.CanComplete,
        Options = scope.Options.Select(option => new TicketSprintBoardOptionDto
        {
            Key = option.Key,
            Name = option.Name,
            State = option.State
        }).ToList()
    };
}
