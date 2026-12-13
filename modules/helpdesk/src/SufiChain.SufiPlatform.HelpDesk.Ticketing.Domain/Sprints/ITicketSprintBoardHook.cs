using Volo.Abp.DependencyInjection;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Sprints;

/// <summary>
/// Board lanes can listen for sprint scope changes without this lane owning board columns.
/// </summary>
public sealed class TicketSprintBoardSignal
{
    public Guid ProjectId { get; init; }

    public Guid SprintId { get; init; }

    public string Change { get; init; } = string.Empty;

    public IReadOnlyList<Guid> TicketIds { get; init; } = [];
}

public interface ITicketSprintBoardHook
{
    Task OnSprintChangedAsync(TicketSprintBoardSignal signal, CancellationToken cancellationToken = default);

    /// <summary>
    /// Scrum boards open on the active sprint. Kanban boards are not filtered.
    /// </summary>
    TicketSprintBoardScope Resolve(TicketSprintBoardRequest request);
}

public class NullTicketSprintBoardHook : ITicketSprintBoardHook, ITransientDependency
{
    public Task OnSprintChangedAsync(TicketSprintBoardSignal signal, CancellationToken cancellationToken = default)
    {
        return Task.CompletedTask;
    }

    public TicketSprintBoardScope Resolve(TicketSprintBoardRequest request) => new();
}

/// <summary>
/// Sprint membership stays on the ticket. The board asks this hook which sprint to show
/// and which cards belong on it. Column layout stays with the board.
/// </summary>
public class TicketSprintBoardHook : ITicketSprintBoardHook, ITransientDependency
{
    public virtual Task OnSprintChangedAsync(TicketSprintBoardSignal signal, CancellationToken cancellationToken = default)
    {
        return Task.CompletedTask;
    }

    public virtual TicketSprintBoardScope Resolve(TicketSprintBoardRequest request) =>
        TicketSprintBoardRules.Resolve(request);

    public static ITicketSprintBoardHook ForBoard(IEnumerable<ITicketSprintBoardHook> hooks) =>
        hooks.FirstOrDefault(hook => hook is not NullTicketSprintBoardHook) ?? new TicketSprintBoardHook();
}
