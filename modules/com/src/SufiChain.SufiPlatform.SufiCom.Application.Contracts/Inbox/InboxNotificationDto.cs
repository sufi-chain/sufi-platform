using System;
using SufiChain.SufiPlatform.SufiCom.Inbox;
using SufiChain.SufiPlatform.Application.Dtos;

namespace SufiChain.SufiPlatform.SufiCom.Inbox;

/// <summary>
/// Inbox notification DTO.
/// </summary>
public class InboxNotificationDto : ExtensibleEntityDto<Guid>
{
    /// <summary>
    /// Correlation id of the published notification
    /// </summary>
    public Guid NotificationId { get; set; }

    /// <summary>
    /// Notification title
    /// </summary>
    public string Title { get; set; } = string.Empty;

    /// <summary>
    /// Notification body
    /// </summary>
    public string? Body { get; set; }

    /// <summary>
    /// Severity level
    /// </summary>
    public InboxNotificationSeverity Severity { get; set; }

    /// <summary>
    /// Category name
    /// </summary>
    public string? Category { get; set; }

    /// <summary>
    /// Logical source (publishing module name)
    /// </summary>
    public string? Source { get; set; }

    /// <summary>
    /// Optional navigation URL
    /// </summary>
    public string? Url { get; set; }

    /// <summary>
    /// Whether the notification has been read
    /// </summary>
    public bool IsRead { get; set; }

    /// <summary>
    /// Time when the notification was read
    /// </summary>
    public DateTime? ReadTime { get; set; }

    /// <summary>
    /// Time when the notification was received
    /// </summary>
    public DateTime CreationTime { get; set; }
}
