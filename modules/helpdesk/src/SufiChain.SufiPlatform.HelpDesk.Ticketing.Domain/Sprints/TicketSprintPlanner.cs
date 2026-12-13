using SufiChain.SufiPlatform.HelpDesk.Ticketing.Tickets;
using Volo.Abp;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Sprints;

public static class TicketSprintPlanner
{
    public static void EnsureNoOtherActive(bool anotherActiveExists)
    {
        if (anotherActiveExists)
        {
            throw new BusinessException(TicketingErrorCodes.SprintAlreadyActive);
        }
    }

    public static void EnsureMoveTarget(TicketSprint source, TicketSprint? target)
    {
        if (target == null)
        {
            return;
        }

        if (target.Id == source.Id || target.ProjectId != source.ProjectId || target.State == TicketSprintState.Completed)
        {
            throw new BusinessException(TicketingErrorCodes.SprintMoveTargetInvalid);
        }
    }

    public static TicketSprintScopeChange AddTicket(TicketSprint sprint, Ticket ticket, Guid changeId, DateTime now)
    {
        EnsureAccepts(sprint);
        if (ticket.ProjectId != sprint.ProjectId)
        {
            throw new BusinessException(TicketingErrorCodes.SprintProjectRequired);
        }

        if (ticket.SprintId == sprint.Id)
        {
            throw new BusinessException(TicketingErrorCodes.TicketInAnotherSprint)
                .WithData("SprintId", sprint.Id);
        }

        if (ticket.SprintId.HasValue)
        {
            throw new BusinessException(TicketingErrorCodes.TicketInAnotherSprint)
                .WithData("SprintId", ticket.SprintId.Value);
        }

        ticket.AssignSprint(sprint.Id);
        return Change(sprint, ticket, changeId, TicketSprintScopeChangeKind.Added, ticket.StoryPoints ?? 0m, now);
    }

    public static TicketSprintScopeChange RemoveTicket(TicketSprint sprint, Ticket ticket, Guid changeId, DateTime now)
    {
        if (ticket.SprintId != sprint.Id)
        {
            throw new BusinessException(TicketingErrorCodes.TicketNotInSprint);
        }

        ticket.ClearSprint();
        return Change(sprint, ticket, changeId, TicketSprintScopeChangeKind.Removed, null, now);
    }

    public static TicketSprintScopeChange? ChangeEstimate(
        TicketSprint? sprint,
        Ticket ticket,
        Guid changeId,
        decimal? storyPoints,
        int? originalEstimateMinutes,
        DateTime now)
    {
        var pointsChanged = ticket.StoryPoints != storyPoints;
        var estimateChanged = ticket.OriginalEstimateMinutes != originalEstimateMinutes;
        ticket.SetPlanningEstimate(storyPoints, originalEstimateMinutes);
        if (sprint == null || ticket.SprintId != sprint.Id || (!pointsChanged && !estimateChanged))
        {
            return null;
        }

        var kind = pointsChanged
            ? TicketSprintScopeChangeKind.PointsChanged
            : TicketSprintScopeChangeKind.EstimateChanged;
        return Change(sprint, ticket, changeId, kind, ticket.StoryPoints ?? 0m, now);
    }

    private static void EnsureAccepts(TicketSprint sprint)
    {
        if (!sprint.AcceptsScope)
        {
            throw new BusinessException(TicketingErrorCodes.SprintClosed);
        }
    }

    private static TicketSprintScopeChange Change(
        TicketSprint sprint,
        Ticket ticket,
        Guid changeId,
        TicketSprintScopeChangeKind kind,
        decimal? storyPointsAfter,
        DateTime now)
    {
        return new TicketSprintScopeChange(
            changeId,
            sprint.TenantId,
            sprint.ProjectId,
            sprint.Id,
            ticket.Id,
            kind,
            storyPointsAfter,
            ticket.OriginalEstimateMinutes,
            now);
    }
}
