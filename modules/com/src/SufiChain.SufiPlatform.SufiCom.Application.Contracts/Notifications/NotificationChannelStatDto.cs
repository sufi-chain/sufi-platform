namespace SufiChain.SufiPlatform.SufiCom.Notifications;

/// <summary>
/// One row of per-channel statistics for the dashboard.
/// </summary>
public class NotificationChannelStatDto
{
    /// <summary>Channel name (InApp, Email, Sms, Voice).</summary>
    public string Channel { get; set; } = string.Empty;

    /// <summary>Total messages sent/published on this channel in the window.</summary>
    public long Sent { get; set; }

    /// <summary>Total messages delivered/received on this channel in the window.</summary>
    public long Received { get; set; }

    /// <summary>Total messages that failed on this channel in the window.</summary>
    public long Failed { get; set; }
}
