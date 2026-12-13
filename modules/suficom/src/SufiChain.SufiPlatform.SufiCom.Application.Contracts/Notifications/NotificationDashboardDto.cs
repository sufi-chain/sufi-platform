using System;
using System.Collections.Generic;

namespace SufiChain.SufiPlatform.SufiCom.Notifications;

/// <summary>
/// Aggregate notification delivery + receipt statistics for the admin dashboard.
/// "Sent" counts come from channel delivery logs (SMS/Voice) and published inbox events;
/// "Received" counts come from the in-app inbox fan-out rows.
/// </summary>
public class NotificationDashboardDto
{
    /// <summary>Total in-app notifications delivered into user inboxes in the window.</summary>
    public long TotalInAppReceived { get; set; }

    /// <summary>Unread in-app notifications currently sitting in inboxes.</summary>
    public long TotalInAppUnread { get; set; }

    /// <summary>Total SMS messages sent (any state) in the window.</summary>
    public long TotalSmsSent { get; set; }

    /// <summary>SMS messages successfully delivered in the window.</summary>
    public long TotalSmsDelivered { get; set; }

    /// <summary>SMS messages that failed in the window.</summary>
    public long TotalSmsFailed { get; set; }

    /// <summary>Total voice calls sent (any state) in the window.</summary>
    public long TotalVoiceSent { get; set; }

    /// <summary>Voice calls successfully delivered in the window.</summary>
    public long TotalVoiceDelivered { get; set; }

    /// <summary>Voice calls that failed in the window.</summary>
    public long TotalVoiceFailed { get; set; }

    /// <summary>Per-channel breakdown used by the dashboard charts/cards.</summary>
    public List<NotificationChannelStatDto> Channels { get; set; } = new();

    /// <summary>Recent in-app inbox activity (newest first).</summary>
    public List<NotificationActivityDto> RecentActivity { get; set; } = new();
}
