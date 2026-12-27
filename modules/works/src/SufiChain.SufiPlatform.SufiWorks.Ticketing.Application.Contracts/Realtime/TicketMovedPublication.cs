using SufiChain.SufiPlatform.SufiWorks.Ticketing.Tickets;

namespace SufiChain.SufiPlatform.SufiWorks.Ticketing.Realtime;

/// <summary>
/// Snapshot for one <c>TicketMovedEto</c>. Status transitions and board drags both pass this
/// to <see cref="ITicketMovedPublisher"/> instead of publishing the event themselves.
/// </summary>
public class TicketMovedPublication
{
    public Guid TicketId { get; set; }

    public string TicketNumber { get; set; } = string.Empty;

    public Guid? ProjectId { get; set; }

    public Guid? TenantId { get; set; }

    public Guid? CategoryId { get; set; }

    public TicketPriority Priority { get; set; }

    public Guid WorkflowStatusId { get; set; }

    public Guid? OrganizationUnitId { get; set; }

    public Guid? AssigneeId { get; set; }

    public Guid? RequesterUserId { get; set; }

    public Guid? BoardId { get; set; }

    public string? FromRank { get; set; }

    public string? ToRank { get; set; }

    public Guid? PreviousWorkflowStatusId { get; set; }

    public bool LeftProject { get; set; }

    public Guid? PreviousProjectId { get; set; }

    public DateTime OccurredAt { get; set; }
}

/// <summary>
/// Single place that publishes a ticket move. A second call for the same ticket in the
/// current unit of work merges into the first event: a real rank change keeps its ranks,
/// and a status change keeps the previous status.
/// </summary>
public interface ITicketMovedPublisher
{
    Task PublishAsync(TicketMovedPublication publication, CancellationToken cancellationToken = default);
}
