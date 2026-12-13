using SufiChain.SufiPlatform.SufiCom.Inbox;
using SufiChain.SufiPlatform.Application.Dtos;

namespace SufiChain.SufiPlatform.SufiCom.Inbox;

/// <summary>
/// Input DTO for querying the current user's inbox notifications.
/// </summary>
public class GetInboxInput : PagedAndSortedResultRequestDto
{
    /// <summary>
    /// When true, only unread notifications are returned
    /// </summary>
    public bool OnlyUnread { get; set; }

    /// <summary>
    /// Filter by category name
    /// </summary>
    public string? Category { get; set; }

    /// <summary>
    /// Filter by severity
    /// </summary>
    public InboxNotificationSeverity? Severity { get; set; }

    /// <summary>
    /// Free-text filter applied to title/body
    /// </summary>
    public string? Filter { get; set; }
}
