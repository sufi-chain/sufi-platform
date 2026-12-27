using SufiChain.SufiPlatform.SufiWorks.Ticketing.Tickets;

namespace SufiChain.SufiPlatform.SufiWorks.Ticketing.Engines;

public class TicketNotificationContext
{
    public Guid TicketId { get; set; }
    public Guid? TenantId { get; set; }
    public Guid? ProjectId { get; set; }
    public string TicketNumber { get; set; } = string.Empty;
    public string EventName { get; set; } = string.Empty;
    public TicketPriority Priority { get; set; }
    public Guid? ActorUserId { get; set; }
    public Guid? AssigneeId { get; set; }
    public Guid? OrganizationUnitId { get; set; }
    public Guid? RequesterUserId { get; set; }
    public string? Message { get; set; }

    /// <summary>Watchers and other people who should hear about the ticket in addition to the requester and assignee.</summary>
    public List<Guid> ExtraRecipientUserIds { get; set; } = [];

    /// <summary>When set, only <see cref="ExtraRecipientUserIds"/> are notified. Used for @mentions.</summary>
    public bool LimitToExtraRecipients { get; set; }
}

/// <summary>
/// Fans out ticket notifications across configured channels (in-app, email, SMS, voice),
/// respecting per-event preferences and feature flags. MVP delivers in-app + email only.
/// </summary>
public interface INotificationDispatcher
{
    Task DispatchAsync(TicketNotificationContext context, CancellationToken cancellationToken = default);
}
