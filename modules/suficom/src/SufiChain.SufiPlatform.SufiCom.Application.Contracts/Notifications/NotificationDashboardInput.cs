using System;

namespace SufiChain.SufiPlatform.SufiCom.Notifications;

/// <summary>
/// Optional filters for the notification dashboard.
/// </summary>
public class NotificationDashboardInput
{
    /// <summary>Inclusive lower bound of the window (UTC). Null = no lower bound.</summary>
    public DateTime? StartDate { get; set; }

    /// <summary>Exclusive upper bound of the window (UTC). Null = no upper bound.</summary>
    public DateTime? EndDate { get; set; }
}
