using System.Globalization;
using Microsoft.AspNetCore.Authorization;
using SufiChain.SufiPlatform.Application.Dtos;
using SufiChain.SufiPlatform.Application.Services;
using SufiChain.SufiPlatform.HelpDesk.Projects;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Permissions;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Repositories;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Sprints;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Tickets;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Workflows;
using Volo.Abp;
using Volo.Abp.Domain.Repositories;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Sprints;

public class TicketSprintAppService : SufiApplicationService, ITicketSprintAppService
{
    private readonly IRepository<TicketSprint, Guid> _sprints;
    private readonly IRepository<TicketSprintScopeChange, Guid> _changes;
    private readonly ITicketRepository _tickets;
    private readonly ITicketWorkflowRepository _workflows;
    private readonly IEnumerable<ITicketEpicMembershipSource> _epicSources;
    private readonly IEnumerable<ITicketSprintBoardHook> _boardHooks;

    public TicketSprintAppService(
        IRepository<TicketSprint, Guid> sprints,
        IRepository<TicketSprintScopeChange, Guid> changes,
        ITicketRepository tickets,
        ITicketWorkflowRepository workflows,
        IEnumerable<ITicketEpicMembershipSource> epicSources,
        IEnumerable<ITicketSprintBoardHook> boardHooks)
    {
        _sprints = sprints;
        _changes = changes;
        _tickets = tickets;
        _workflows = workflows;
        _epicSources = epicSources;
        _boardHooks = boardHooks;
    }

    [Authorize(TicketingPermissions.Tickets.Default)]
    public virtual async Task<List<TicketSprintDto>> GetOpenListAsync(Guid projectId)
    {
        await HelpDeskProjectAccessLookup.EnsureAsync(LazyServiceProvider, projectId);
        var sprints = await SprintsInProjectAsync(projectId);
        return sprints
            .Where(sprint => sprint.State != TicketSprintState.Completed)
            .OrderBy(sprint => sprint.StartOn)
            .Select(MapSprint)
            .ToList();
    }

    [Authorize(TicketingPermissions.Tickets.Default)]
    public virtual async Task<TicketSprintBoardDto> GetBoardAsync(GetSprintBoardInput input)
    {
        await HelpDeskProjectAccessLookup.EnsureAsync(LazyServiceProvider, input.ProjectId);
        var sprints = await SprintsInProjectAsync(input.ProjectId);
        var take = input.MaxResultCount is < 1 or > 100 ? 50 : input.MaxResultCount;
        var backlogQuery = (await _tickets.GetQueryableAsync())
            .Where(ticket => ticket.ProjectId == input.ProjectId && ticket.SprintId == null);
        var total = await AsyncExecuter.CountAsync(backlogQuery);
        var page = await AsyncExecuter.ToListAsync(
            backlogQuery.OrderByDescending(ticket => ticket.CreationTime).Skip(input.SkipCount).Take(take));
        await BindAsync(page);

        var burndownSprint = sprints.FirstOrDefault(sprint => sprint.Id == input.BurndownSprintId)
            ?? sprints.FirstOrDefault(sprint => sprint.State == TicketSprintState.Active);
        TicketSprintBurndownDto? burndown = null;
        if (burndownSprint != null)
        {
            burndown = await BuildBurndownAsync(burndownSprint);
        }

        var velocity = await BuildVelocityAsync(sprints);
        return new TicketSprintBoardDto
        {
            Sprints = sprints.OrderByDescending(sprint => sprint.StartOn).Select(MapSprint).ToList(),
            Backlog = new PagedResultDto<TicketPlanningItemDto>(total, page.Select(MapItem).ToList()),
            Burndown = burndown,
            Velocity = velocity
        };
    }

    [Authorize(TicketingPermissions.Tickets.Default)]
    public virtual async Task<List<TicketEpicProgressDto>> GetEpicProgressAsync(Guid projectId)
    {
        await HelpDeskProjectAccessLookup.EnsureAsync(LazyServiceProvider, projectId);
        var source = _epicSources.FirstOrDefault(item => item is not NullTicketEpicMembershipSource)
            ?? _epicSources.FirstOrDefault();
        var memberships = source == null
            ? []
            : await source.GetMembershipsAsync(projectId);
        var childIds = memberships.SelectMany(item => item.ChildTicketIds).Distinct().ToList();
        var tickets = childIds.Count == 0
            ? []
            : await AsyncExecuter.ToListAsync(
                (await _tickets.GetQueryableAsync()).Where(ticket => ticket.ProjectId == projectId && childIds.Contains(ticket.Id)));
        await BindAsync(tickets);
        var work = tickets.ToDictionary(
            ticket => ticket.Id,
            ticket => new TicketEpicWork
            {
                TicketId = ticket.Id,
                StoryPoints = ticket.StoryPoints ?? 0m,
                OriginalEstimateMinutes = ticket.OriginalEstimateMinutes ?? 0,
                IsDone = ticket.TryGetBoundStatus() is { IsFinal: true, IsCancelled: false }
            });
        return TicketEpicProgressCalculator.Calculate(memberships, work)
            .Select(item => new TicketEpicProgressDto
            {
                EpicTicketId = item.EpicTicketId,
                Subject = item.Subject,
                ChildCount = item.ChildCount,
                DoneCount = item.DoneCount,
                TotalPoints = item.TotalPoints,
                DonePoints = item.DonePoints,
                TotalEstimateMinutes = item.TotalEstimateMinutes,
                DoneEstimateMinutes = item.DoneEstimateMinutes,
                ProgressPercent = item.ProgressPercent
            })
            .ToList();
    }

    [Authorize(TicketingPermissions.ManageSprints)]
    public virtual async Task<TicketSprintDto> CreateAsync(SaveTicketSprintInput input)
    {
        await HelpDeskProjectAccessLookup.EnsureAsync(LazyServiceProvider, input.ProjectId);
        var sprint = new TicketSprint(
            GuidGenerator.Create(),
            CurrentTenant.Id,
            input.ProjectId,
            input.Name,
            input.Goal,
            input.StartOn,
            input.EndOn);
        await _sprints.InsertAsync(sprint, autoSave: true);
        return MapSprint(sprint);
    }

    [Authorize(TicketingPermissions.ManageSprints)]
    public virtual async Task<TicketSprintDto> UpdateAsync(Guid id, SaveTicketSprintInput input)
    {
        var sprint = await _sprints.GetAsync(id);
        await HelpDeskProjectAccessLookup.EnsureAsync(LazyServiceProvider, sprint.ProjectId);
        if (input.ProjectId != sprint.ProjectId)
        {
            throw new BusinessException(TicketingErrorCodes.SprintProjectRequired);
        }

        sprint.Revise(input.Name, input.Goal, input.StartOn, input.EndOn);
        await _sprints.UpdateAsync(sprint, autoSave: true);
        return MapSprint(sprint);
    }

    [Authorize(TicketingPermissions.ManageSprints)]
    public virtual async Task DeleteAsync(Guid id)
    {
        var sprint = await _sprints.GetAsync(id);
        await HelpDeskProjectAccessLookup.EnsureAsync(LazyServiceProvider, sprint.ProjectId);
        if (sprint.State != TicketSprintState.Planned)
        {
            throw new BusinessException(TicketingErrorCodes.SprintNotPlanned);
        }

        var tickets = await TicketsInSprintAsync(sprint.Id);
        var now = Clock.Now;
        foreach (var ticket in tickets)
        {
            await _changes.InsertAsync(TicketSprintPlanner.RemoveTicket(sprint, ticket, GuidGenerator.Create(), now), autoSave: false);
            await _tickets.UpdateAsync(ticket, autoSave: false);
        }

        await _sprints.DeleteAsync(sprint, autoSave: true);
    }

    [Authorize(TicketingPermissions.ManageSprints)]
    public virtual async Task<TicketSprintDto> StartAsync(Guid id)
    {
        var sprint = await _sprints.GetAsync(id);
        await HelpDeskProjectAccessLookup.EnsureAsync(LazyServiceProvider, sprint.ProjectId);
        var another = await AsyncExecuter.AnyAsync(
            (await _sprints.GetQueryableAsync()).Where(item =>
                item.ProjectId == sprint.ProjectId &&
                item.State == TicketSprintState.Active &&
                item.Id != sprint.Id));
        TicketSprintPlanner.EnsureNoOtherActive(another);
        sprint.Start(Clock.Now);
        await _sprints.UpdateAsync(sprint, autoSave: true);
        var tickets = await TicketsInSprintAsync(sprint.Id);
        await SignalAsync(sprint, "Started", tickets.Select(ticket => ticket.Id).ToList());
        return MapSprint(sprint);
    }

    [Authorize(TicketingPermissions.ManageSprints)]
    public virtual async Task<TicketSprintDto> CompleteAsync(Guid id, CompleteTicketSprintInput input)
    {
        var sprint = await _sprints.GetAsync(id);
        await HelpDeskProjectAccessLookup.EnsureAsync(LazyServiceProvider, sprint.ProjectId);
        TicketSprint? target = null;
        if (input.MoveUnfinishedToSprintId.HasValue)
        {
            target = await _sprints.GetAsync(input.MoveUnfinishedToSprintId.Value);
            await HelpDeskProjectAccessLookup.EnsureAsync(LazyServiceProvider, target.ProjectId);
        }

        TicketSprintPlanner.EnsureMoveTarget(sprint, target);
        var tickets = await TicketsInSprintAsync(sprint.Id);
        await BindAsync(tickets);
        var now = Clock.Now;
        var moved = new List<Guid>();
        foreach (var ticket in tickets)
        {
            var status = ticket.TryGetBoundStatus();
            if (status is { IsFinal: true } or { IsCancelled: true })
            {
                continue;
            }

            await _changes.InsertAsync(TicketSprintPlanner.RemoveTicket(sprint, ticket, GuidGenerator.Create(), now), autoSave: false);
            if (target != null)
            {
                await _changes.InsertAsync(TicketSprintPlanner.AddTicket(target, ticket, GuidGenerator.Create(), now), autoSave: false);
            }

            await _tickets.UpdateAsync(ticket, autoSave: false);
            moved.Add(ticket.Id);
        }

        sprint.Complete(now);
        await _sprints.UpdateAsync(sprint, autoSave: true);
        await SignalAsync(sprint, "Completed", moved);
        return MapSprint(sprint);
    }

    [Authorize(TicketingPermissions.ManageSprints)]
    public virtual async Task AddTicketsAsync(Guid sprintId, SprintTicketIdsInput input)
    {
        var sprint = await _sprints.GetAsync(sprintId);
        await HelpDeskProjectAccessLookup.EnsureAsync(LazyServiceProvider, sprint.ProjectId);
        var tickets = await LoadTicketsAsync(input.TicketIds);
        await BindAsync(tickets);
        var now = Clock.Now;
        foreach (var ticket in tickets)
        {
            await HelpDeskProjectAccessLookup.EnsureAsync(LazyServiceProvider, ticket.ProjectId);
            await _changes.InsertAsync(TicketSprintPlanner.AddTicket(sprint, ticket, GuidGenerator.Create(), now), autoSave: false);
            await _tickets.UpdateAsync(ticket, autoSave: false);
        }

        await SignalAsync(sprint, "Scope", tickets.Select(ticket => ticket.Id).ToList());
    }

    [Authorize(TicketingPermissions.ManageSprints)]
    public virtual async Task RemoveTicketsAsync(Guid sprintId, SprintTicketIdsInput input)
    {
        var sprint = await _sprints.GetAsync(sprintId);
        await HelpDeskProjectAccessLookup.EnsureAsync(LazyServiceProvider, sprint.ProjectId);
        var tickets = await LoadTicketsAsync(input.TicketIds);
        var now = Clock.Now;
        foreach (var ticket in tickets)
        {
            await HelpDeskProjectAccessLookup.EnsureAsync(LazyServiceProvider, ticket.ProjectId);
            await _changes.InsertAsync(TicketSprintPlanner.RemoveTicket(sprint, ticket, GuidGenerator.Create(), now), autoSave: false);
            await _tickets.UpdateAsync(ticket, autoSave: false);
        }

        await SignalAsync(sprint, "Scope", tickets.Select(ticket => ticket.Id).ToList());
    }

    [Authorize(TicketingPermissions.ManageSprints)]
    public virtual async Task SetEstimateAsync(Guid ticketId, SetTicketEstimateInput input)
    {
        var ticket = await _tickets.GetAsync(ticketId);
        await HelpDeskProjectAccessLookup.EnsureAsync(LazyServiceProvider, ticket.ProjectId);
        TicketSprint? sprint = null;
        if (ticket.SprintId.HasValue)
        {
            sprint = await _sprints.FindAsync(ticket.SprintId.Value);
            if (sprint is { AcceptsScope: false })
            {
                throw new BusinessException(TicketingErrorCodes.SprintClosed);
            }
        }

        var change = TicketSprintPlanner.ChangeEstimate(
            sprint,
            ticket,
            GuidGenerator.Create(),
            input.StoryPoints,
            input.OriginalEstimateMinutes,
            Clock.Now);
        if (change != null)
        {
            await _changes.InsertAsync(change, autoSave: false);
        }

        await _tickets.UpdateAsync(ticket, autoSave: true);
    }

    private async Task<List<TicketSprint>> SprintsInProjectAsync(Guid projectId)
    {
        return await AsyncExecuter.ToListAsync(
            (await _sprints.GetQueryableAsync()).Where(sprint => sprint.ProjectId == projectId));
    }

    private async Task<List<Ticket>> TicketsInSprintAsync(Guid sprintId)
    {
        return await AsyncExecuter.ToListAsync(
            (await _tickets.GetQueryableAsync()).Where(ticket => ticket.SprintId == sprintId));
    }

    private async Task<List<Ticket>> LoadTicketsAsync(IReadOnlyCollection<Guid> ids)
    {
        if (ids.Count == 0)
        {
            return [];
        }

        return await AsyncExecuter.ToListAsync(
            (await _tickets.GetQueryableAsync()).Where(ticket => ids.Contains(ticket.Id)));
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

    private async Task<TicketSprintBurndownDto> BuildBurndownAsync(TicketSprint sprint)
    {
        var changes = await ChangesForAsync([sprint.Id]);
        var outcomes = await OutcomesAsync(changes);
        var chart = TicketSprintCharts.Burndown(sprint, changes, outcomes, Clock.Now);
        return new TicketSprintBurndownDto
        {
            SprintId = sprint.Id,
            Name = sprint.Name,
            Commitment = chart.Commitment,
            Points = chart.Points.Select(point => new TicketSprintBurndownPointDto
            {
                Day = point.Day,
                Ideal = point.Ideal,
                Remaining = point.Remaining
            }).ToList()
        };
    }

    private async Task<List<TicketVelocityBarDto>> BuildVelocityAsync(IReadOnlyList<TicketSprint> sprints)
    {
        var completed = sprints.Where(sprint => sprint.State == TicketSprintState.Completed).Select(sprint => sprint.Id).ToList();
        var changes = await ChangesForAsync(completed);
        var outcomes = await OutcomesAsync(changes);
        return TicketSprintCharts.Velocity(sprints.ToList(), changes, outcomes)
            .Select(bar => new TicketVelocityBarDto
            {
                SprintId = bar.SprintId,
                Name = bar.Name,
                CommittedPoints = bar.CommittedPoints,
                CompletedPoints = bar.CompletedPoints
            })
            .ToList();
    }

    private async Task<List<TicketSprintScopeChange>> ChangesForAsync(IReadOnlyCollection<Guid> sprintIds)
    {
        if (sprintIds.Count == 0)
        {
            return [];
        }

        return await AsyncExecuter.ToListAsync(
            (await _changes.GetQueryableAsync()).Where(change => sprintIds.Contains(change.SprintId)));
    }

    private async Task<List<SprintTicketOutcome>> OutcomesAsync(IReadOnlyList<TicketSprintScopeChange> changes)
    {
        var ids = changes.Select(change => change.TicketId).Distinct().ToList();
        var tickets = await LoadTicketsAsync(ids);
        await BindAsync(tickets);
        var outcomes = new List<SprintTicketOutcome>();
        foreach (var ticket in tickets)
        {
            var status = ticket.TryGetBoundStatus();
            if (status is { IsFinal: true, IsCancelled: false })
            {
                outcomes.Add(new SprintTicketOutcome(
                    ticket.Id,
                    ticket.ClosedAt ?? ticket.ResolvedAt ?? ticket.LastModificationTime ?? ticket.CreationTime,
                    true));
            }
            else if (status is { IsCancelled: true })
            {
                outcomes.Add(new SprintTicketOutcome(
                    ticket.Id,
                    ticket.LastModificationTime ?? ticket.CreationTime,
                    false));
            }
        }

        return outcomes;
    }

    private async Task SignalAsync(TicketSprint sprint, string change, IReadOnlyList<Guid> ticketIds)
    {
        var signal = new TicketSprintBoardSignal
        {
            ProjectId = sprint.ProjectId,
            SprintId = sprint.Id,
            Change = change,
            TicketIds = ticketIds
        };
        foreach (var hook in _boardHooks)
        {
            await hook.OnSprintChangedAsync(signal);
        }
    }

    private static TicketSprintDto MapSprint(TicketSprint sprint) => new()
    {
        Id = sprint.Id,
        ProjectId = sprint.ProjectId,
        Name = sprint.Name,
        Goal = sprint.Goal,
        StartOn = sprint.StartOn,
        EndOn = sprint.EndOn,
        State = sprint.State,
        StartedAt = sprint.StartedAt,
        CompletedAt = sprint.CompletedAt
    };

    private static TicketPlanningItemDto MapItem(Ticket ticket)
    {
        var status = ticket.TryGetBoundStatus();
        return new TicketPlanningItemDto
        {
            Id = ticket.Id,
            Number = ticket.Number,
            Subject = ticket.Subject,
            SprintId = ticket.SprintId,
            StoryPoints = ticket.StoryPoints,
            OriginalEstimateMinutes = ticket.OriginalEstimateMinutes,
            IsFinal = status?.IsFinal ?? false,
            IsCancelled = status?.IsCancelled ?? false,
            WorkflowStatusName = status?.Name.Resolve(CultureInfo.CurrentUICulture.Name, "en", null) ?? string.Empty
        };
    }
}
