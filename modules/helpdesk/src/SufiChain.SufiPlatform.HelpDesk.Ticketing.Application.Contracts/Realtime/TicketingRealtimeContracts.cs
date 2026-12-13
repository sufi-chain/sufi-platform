namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Realtime;

public enum TicketingRealtimeKind
{
    Created = 0,
    Updated = 1,
    Transitioned = 2,
    Moved = 3,
    Deleted = 4
}

/// <summary>
/// Small push payload for board and ticket pages. It carries ids, not the ticket body.
/// </summary>
[Serializable]
public class TicketingRealtimeEventDto
{
    public TicketingRealtimeKind Kind { get; set; }

    public Guid TicketId { get; set; }

    public string TicketNumber { get; set; } = string.Empty;

    public Guid? ProjectId { get; set; }

    public Guid? TenantId { get; set; }

    public Guid WorkflowStatusId { get; set; }

    public Guid? PreviousWorkflowStatusId { get; set; }

    /// <summary>Lexicographic board rank after the change, when the publisher knows it.</summary>
    public string? Rank { get; set; }

    /// <summary>True when the ticket left <see cref="PreviousProjectId"/>. Null there is the no-project board.</summary>
    public bool LeftProject { get; set; }

    public Guid? PreviousProjectId { get; set; }

    public DateTime OccurredAt { get; set; }
}

public interface ITicketingHubClient
{
    Task TicketChanged(TicketingRealtimeEventDto change);
}

/// <summary>
/// Pushes a ticket change to the tenant-scoped ticket and project groups.
/// Board code can call this for a rank move, or raise <c>TicketMovedEto</c>.
/// </summary>
public interface ITicketingRealtimePublisher
{
    Task PublishAsync(TicketingRealtimeEventDto change, CancellationToken cancellationToken = default);
}

public interface ITicketingRealtimeAccessChecker
{
    Task<bool> CanSubscribeToTicketAsync(Guid ticketId, CancellationToken cancellationToken = default);

    Task<bool> CanSubscribeToProjectAsync(Guid? projectId, CancellationToken cancellationToken = default);
}

public static class TicketingRealtimeGroups
{
    public static string Ticket(Guid? tenantId, Guid ticketId) =>
        $"ticketing:{Tenant(tenantId)}:ticket:{ticketId:N}";

    public static string Project(Guid? tenantId, Guid? projectId) =>
        $"ticketing:{Tenant(tenantId)}:project:{Project(projectId)}";

    public static string Tenant(Guid? tenantId) =>
        tenantId is Guid id && id != Guid.Empty ? id.ToString("N") : "host";

    public static string Project(Guid? projectId) =>
        projectId is Guid id && id != Guid.Empty ? id.ToString("N") : "none";

    /// <summary>Project groups that should see this change. A project move includes the previous project.</summary>
    public static IReadOnlyList<string> ProjectAudiences(TicketingRealtimeEventDto change)
    {
        var current = Project(change.TenantId, change.ProjectId);
        if (!change.LeftProject)
        {
            return [current];
        }

        var previous = Project(change.TenantId, change.PreviousProjectId);
        return previous == current ? [current] : [current, previous];
    }
}

public static class TicketingRealtimeRoutes
{
    public const string Hub = "/signalr-hubs/ticketing";
}

public static class TicketingHubMethods
{
    public const string JoinTicket = "JoinTicketAsync";

    public const string LeaveTicket = "LeaveTicketAsync";

    public const string JoinProject = "JoinProjectAsync";

    public const string LeaveProject = "LeaveProjectAsync";

    public const string TicketChanged = nameof(ITicketingHubClient.TicketChanged);
}
