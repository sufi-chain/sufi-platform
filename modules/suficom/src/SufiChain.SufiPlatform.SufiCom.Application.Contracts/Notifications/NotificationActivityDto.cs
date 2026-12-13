using System;
using SufiChain.SufiPlatform.Application.Dtos;

namespace SufiChain.SufiPlatform.SufiCom.Notifications;

/// <summary>
/// A recent inbox activity row shown on the dashboard.
/// </summary>
public class NotificationActivityDto : EntityDto<Guid>
{
    public Guid NotificationId { get; set; }

    public string Title { get; set; } = string.Empty;

    public string? Category { get; set; }

    public string? Source { get; set; }

    public InboxNotificationSeverity Severity { get; set; }

    public bool IsRead { get; set; }

    public DateTime CreationTime { get; set; }
}
