namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Sprints;

public sealed record SprintTicketOutcome(Guid TicketId, DateTime? LeftRemainingAt, bool CountsAsCompleted);

public sealed class SprintBurndownPoint
{
    public DateTime Day { get; init; }

    public decimal Ideal { get; init; }

    public decimal Remaining { get; init; }
}

public sealed class SprintBurndown
{
    public decimal Commitment { get; init; }

    public IReadOnlyList<SprintBurndownPoint> Points { get; init; } = [];
}

public sealed class SprintVelocityBar
{
    public Guid SprintId { get; init; }

    public string Name { get; init; } = string.Empty;

    public decimal CommittedPoints { get; init; }

    public decimal CompletedPoints { get; init; }
}

public static class TicketSprintCharts
{
    public static SprintBurndown Burndown(
        TicketSprint sprint,
        IReadOnlyList<TicketSprintScopeChange> changes,
        IReadOnlyList<SprintTicketOutcome> outcomes,
        DateTime today)
    {
        if (sprint.State == TicketSprintState.Planned || sprint.StartedAt == null)
        {
            return new SprintBurndown();
        }

        var start = DateOnly.FromDateTime(sprint.StartOn);
        var end = DateOnly.FromDateTime(sprint.EndOn);
        var todayDate = DateOnly.FromDateTime(TicketSprint.UtcDate(today));
        var last = todayDate;
        if (sprint.CompletedAt.HasValue)
        {
            var completed = DateOnly.FromDateTime(TicketSprint.UtcDate(sprint.CompletedAt.Value));
            if (completed < last)
            {
                last = completed;
            }
        }

        if (end < last)
        {
            last = end;
        }

        if (last < start)
        {
            last = start;
        }

        var commitment = Sum(InScope(changes, sprint.StartedAt.Value));
        var span = end.DayNumber - start.DayNumber;
        var points = new List<SprintBurndownPoint>();
        for (var day = start; day <= last; day = day.AddDays(1))
        {
            var endOfDay = day.ToDateTime(new TimeOnly(23, 59, 59), DateTimeKind.Utc);
            var remaining = Sum(InScope(changes, endOfDay).Where(item => StillRemaining(item.Key, outcomes, endOfDay)));
            decimal ideal;
            if (span <= 0)
            {
                ideal = day == end ? 0m : commitment;
            }
            else
            {
                ideal = commitment * (1m - (decimal)(day.DayNumber - start.DayNumber) / span);
            }

            if (ideal < 0m)
            {
                ideal = 0m;
            }

            points.Add(new SprintBurndownPoint
            {
                Day = day.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc),
                Ideal = decimal.Round(ideal, 2, MidpointRounding.AwayFromZero),
                Remaining = decimal.Round(remaining, 2, MidpointRounding.AwayFromZero)
            });
        }

        return new SprintBurndown
        {
            Commitment = decimal.Round(commitment, 2, MidpointRounding.AwayFromZero),
            Points = points
        };
    }

    public static IReadOnlyList<SprintVelocityBar> Velocity(
        IReadOnlyList<TicketSprint> sprints,
        IReadOnlyList<TicketSprintScopeChange> changes,
        IReadOnlyList<SprintTicketOutcome> outcomes)
    {
        var bars = new List<SprintVelocityBar>();
        foreach (var sprint in sprints.Where(item => item.State == TicketSprintState.Completed && item.StartedAt.HasValue && item.CompletedAt.HasValue)
                     .OrderBy(item => item.CompletedAt))
        {
            var committed = Sum(InScope(changes.Where(change => change.SprintId == sprint.Id), sprint.StartedAt!.Value));
            var finished = InScope(changes.Where(change => change.SprintId == sprint.Id), sprint.CompletedAt!.Value)
                .Where(item => outcomes.Any(outcome =>
                    outcome.TicketId == item.Key &&
                    outcome.CountsAsCompleted &&
                    outcome.LeftRemainingAt.HasValue &&
                    outcome.LeftRemainingAt.Value <= sprint.CompletedAt.Value))
                .Sum(item => item.Value);
            bars.Add(new SprintVelocityBar
            {
                SprintId = sprint.Id,
                Name = sprint.Name,
                CommittedPoints = decimal.Round(committed, 2, MidpointRounding.AwayFromZero),
                CompletedPoints = decimal.Round(finished, 2, MidpointRounding.AwayFromZero)
            });
        }

        return bars;
    }

    public static Dictionary<Guid, decimal> InScope(IEnumerable<TicketSprintScopeChange> changes, DateTime at)
    {
        var state = new Dictionary<Guid, decimal>();
        foreach (var change in changes.Where(item => item.OccurredAt <= at).OrderBy(item => item.OccurredAt).ThenBy(item => item.Kind))
        {
            switch (change.Kind)
            {
                case TicketSprintScopeChangeKind.Added:
                    state[change.TicketId] = change.StoryPointsAfter ?? 0m;
                    break;
                case TicketSprintScopeChangeKind.Removed:
                    state.Remove(change.TicketId);
                    break;
                case TicketSprintScopeChangeKind.PointsChanged:
                    if (state.ContainsKey(change.TicketId))
                    {
                        state[change.TicketId] = change.StoryPointsAfter ?? 0m;
                    }

                    break;
            }
        }

        return state;
    }

    private static bool StillRemaining(Guid ticketId, IReadOnlyList<SprintTicketOutcome> outcomes, DateTime at)
    {
        var outcome = outcomes.FirstOrDefault(item => item.TicketId == ticketId);
        return outcome == null || outcome.LeftRemainingAt == null || outcome.LeftRemainingAt.Value > at;
    }

    private static decimal Sum(IEnumerable<KeyValuePair<Guid, decimal>> items) => items.Sum(item => item.Value);

    private static decimal Sum(Dictionary<Guid, decimal> items) => items.Values.Sum();
}
