using System;

namespace SufiChain.SufiPlatform.SufiCom.Inbox;

/// <summary>
/// Strongly-typed criteria for querying a user's inbox notifications.
/// </summary>
public class InboxNotificationSearchCriteria
{
    public Guid UserId { get; set; }

    /// <summary>
    /// When true, only unread notifications are returned.
    /// </summary>
    public bool OnlyUnread { get; set; }

    /// <summary>
    /// Optional category filter.
    /// </summary>
    public string? Category { get; set; }

    /// <summary>
    /// Optional severity filter.
    /// </summary>
    public InboxNotificationSeverity? Severity { get; set; }

    /// <summary>
    /// Optional free-text filter applied to title/body.
    /// </summary>
    public string? Filter { get; set; }

    public int SkipCount { get; set; }

    public int MaxResultCount { get; set; } = 10;

    public string? Sorting { get; set; }
}
