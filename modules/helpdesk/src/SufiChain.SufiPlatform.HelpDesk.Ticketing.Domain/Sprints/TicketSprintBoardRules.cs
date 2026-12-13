using SufiChain.SufiPlatform.HelpDesk.Ticketing.Boards;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Sprints;

public sealed class TicketSprintBoardSprint
{
    public Guid Id { get; init; }

    public string Name { get; init; } = string.Empty;

    public string? Goal { get; init; }

    public DateTime StartOn { get; init; }

    public DateTime EndOn { get; init; }

    public TicketSprintState State { get; init; }
}

public sealed class TicketSprintBoardCard
{
    public Guid? SprintId { get; init; }

    public decimal StoryPoints { get; init; }

    public bool IsDone { get; init; }

    public bool IsCancelled { get; init; }
}

public sealed class TicketSprintBoardOption
{
    public string Key { get; init; } = string.Empty;

    public string Name { get; init; } = string.Empty;

    public TicketSprintState? State { get; init; }
}

public sealed class TicketSprintBoardRequest
{
    public TicketBoardKind Kind { get; init; }

    public string? Selection { get; init; }

    public IReadOnlyList<TicketSprintBoardSprint> Sprints { get; init; } = [];

    public IReadOnlyList<TicketSprintBoardCard> Cards { get; init; } = [];
}

public sealed class TicketSprintBoardScope
{
    public bool Applies { get; init; }

    public bool Backlog { get; init; }

    public Guid? SprintId { get; init; }

    public string Selection { get; init; } = string.Empty;

    public string Name { get; init; } = string.Empty;

    public string? Goal { get; init; }

    public DateTime? StartOn { get; init; }

    public DateTime? EndOn { get; init; }

    public TicketSprintState? State { get; init; }

    public bool CanStart { get; init; }

    public bool CanComplete { get; init; }

    public decimal ProgressPercent { get; set; }

    public IReadOnlyList<TicketSprintBoardOption> Options { get; init; } = [];

    public bool Includes(Guid? ticketSprintId)
    {
        if (!Applies)
        {
            return true;
        }

        if (Backlog)
        {
            return ticketSprintId is null || ticketSprintId == Guid.Empty;
        }

        return SprintId.HasValue && ticketSprintId == SprintId;
    }
}

public static class TicketSprintBoardRules
{
    public static TicketSprintBoardScope Resolve(TicketSprintBoardRequest request)
    {
        var sprints = request.Sprints ?? [];
        if (request.Kind != TicketBoardKind.Scrum)
        {
            return new TicketSprintBoardScope();
        }

        var choice = Choose(sprints, request.Selection);
        var scope = choice.Backlog
            ? Backlog(sprints)
            : Sprint(choice.Sprint!, sprints);
        scope.ProgressPercent = Progress(scope, request.Cards ?? []);
        return scope;
    }

    private readonly record struct SprintChoice(bool Backlog, TicketSprintBoardSprint? Sprint);

    private static SprintChoice Choose(IReadOnlyList<TicketSprintBoardSprint> sprints, string? selection)
    {
        var active = sprints.FirstOrDefault(sprint => sprint.State == TicketSprintState.Active);
        var text = selection?.Trim();
        if (string.IsNullOrEmpty(text) ||
            string.Equals(text, TicketSprintBoardSelection.Active, StringComparison.OrdinalIgnoreCase))
        {
            return active == null ? new SprintChoice(true, null) : new SprintChoice(false, active);
        }

        if (string.Equals(text, TicketSprintBoardSelection.Backlog, StringComparison.OrdinalIgnoreCase))
        {
            return new SprintChoice(true, null);
        }

        if (Guid.TryParse(text, out var id))
        {
            var match = sprints.FirstOrDefault(sprint => sprint.Id == id);
            if (match != null)
            {
                return new SprintChoice(false, match);
            }
        }

        return active == null ? new SprintChoice(true, null) : new SprintChoice(false, active);
    }

    private static TicketSprintBoardScope Backlog(IReadOnlyList<TicketSprintBoardSprint> sprints) => new()
    {
        Applies = true,
        Backlog = true,
        Selection = TicketSprintBoardSelection.Backlog,
        Options = Options(sprints)
    };

    private static TicketSprintBoardScope Sprint(TicketSprintBoardSprint sprint, IReadOnlyList<TicketSprintBoardSprint> sprints) => new()
    {
        Applies = true,
        SprintId = sprint.Id,
        Selection = sprint.Id.ToString("D"),
        Name = sprint.Name,
        Goal = sprint.Goal,
        StartOn = sprint.StartOn,
        EndOn = sprint.EndOn,
        State = sprint.State,
        CanStart = sprint.State == TicketSprintState.Planned,
        CanComplete = sprint.State == TicketSprintState.Active,
        Options = Options(sprints)
    };

    private static List<TicketSprintBoardOption> Options(IReadOnlyList<TicketSprintBoardSprint> sprints)
    {
        var options = new List<TicketSprintBoardOption>
        {
            new() { Key = TicketSprintBoardSelection.Backlog }
        };
        options.AddRange(sprints
            .OrderBy(sprint => sprint.State switch
            {
                TicketSprintState.Active => 0,
                TicketSprintState.Planned => 1,
                _ => 2
            })
            .ThenBy(sprint => sprint.StartOn)
            .ThenBy(sprint => sprint.Name, StringComparer.Ordinal)
            .Select(sprint => new TicketSprintBoardOption
            {
                Key = sprint.Id.ToString("D"),
                Name = sprint.Name,
                State = sprint.State
            }));
        return options;
    }

    public static decimal Progress(TicketSprintBoardScope scope, IReadOnlyList<TicketSprintBoardCard> cards)
    {
        if (!scope.Applies || scope.Backlog || scope.SprintId == null)
        {
            return 0m;
        }

        var inSprint = cards
            .Where(card => card.SprintId == scope.SprintId && !card.IsCancelled)
            .ToList();
        if (inSprint.Count == 0)
        {
            return 0m;
        }

        var points = inSprint.Sum(card => card.StoryPoints);
        if (points > 0m)
        {
            var done = inSprint.Where(card => card.IsDone).Sum(card => card.StoryPoints);
            return decimal.Round(100m * done / points, 0, MidpointRounding.AwayFromZero);
        }

        var doneCount = inSprint.Count(card => card.IsDone);
        return decimal.Round(100m * doneCount / inSprint.Count, 0, MidpointRounding.AwayFromZero);
    }
}
