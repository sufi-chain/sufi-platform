namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Budgets;

/// <summary>
/// One project's budgets, rates, manual costs, and the read models other lanes fill in.
/// Work logs come from time tracking. Remaining estimates come from the estimate lane.
/// </summary>
public sealed class HelpDeskBudgetLedger
{
    public Guid ProjectId { get; init; }

    public IReadOnlyList<ProjectBudget> Budgets { get; init; } = [];

    public IReadOnlyList<BudgetWorkLogBlockSetting> BlockSettings { get; init; } = [];

    public IReadOnlyList<RoleHourlyCostRate> RoleRates { get; init; } = [];

    public IReadOnlyList<PersonHourlyCostRate> PersonRates { get; init; } = [];

    public IReadOnlyList<BudgetManualCostLine> ManualCosts { get; init; } = [];

    public IReadOnlyList<HelpDeskWorkLogSnapshot> WorkLogs { get; init; } = [];

    public IReadOnlyList<HelpDeskRemainingEstimateSlice> RemainingEstimates { get; init; } = [];
}

/// <summary>
/// Hours already logged. Lane L-D2 owns the work-log entity and replaces <see cref="IHelpDeskWorkLogQuery"/>.
/// </summary>
public sealed class HelpDeskWorkLogSnapshot
{
    public Guid Id { get; init; }

    public Guid ProjectId { get; init; }

    public Guid? BoardId { get; init; }

    public Guid? TicketId { get; init; }

    public Guid? EpicTicketId { get; init; }

    public Guid UserId { get; init; }

    public IReadOnlyList<Guid> RoleIds { get; init; } = [];

    public decimal Hours { get; init; }

    public DateTime LoggedAt { get; init; }
}

/// <summary>
/// Hours still expected. Lane L-D1 owns estimates and replaces <see cref="IHelpDeskRemainingEstimateQuery"/>.
/// </summary>
public sealed class HelpDeskRemainingEstimateSlice
{
    public Guid? TicketId { get; init; }

    public Guid? EpicTicketId { get; init; }

    public Guid? UserId { get; init; }

    public IReadOnlyList<Guid> RoleIds { get; init; } = [];

    public decimal Hours { get; init; }

    public DateTime AsOf { get; init; }
}

public interface IHelpDeskWorkLogQuery
{
    Task<IReadOnlyList<HelpDeskWorkLogSnapshot>> GetByProjectAsync(
        Guid projectId,
        CancellationToken cancellationToken = default);
}

public interface IHelpDeskRemainingEstimateQuery
{
    Task<IReadOnlyList<HelpDeskRemainingEstimateSlice>> GetByProjectAsync(
        Guid projectId,
        CancellationToken cancellationToken = default);
}

/// <summary>
/// Called by time tracking before a work log is stored, and before an edit that raises hours or cost.
/// Deletes are not checked. A person's rate still overrides the role rate inside the cost.
/// </summary>
public interface IHelpDeskBudgetWorkLogGuard
{
    Task EnsureAllowedAsync(HelpDeskWorkLogSnapshot entry, CancellationToken cancellationToken = default);

    Task EnsureEditAllowedAsync(
        HelpDeskWorkLogSnapshot previous,
        HelpDeskWorkLogSnapshot updated,
        CancellationToken cancellationToken = default);
}
