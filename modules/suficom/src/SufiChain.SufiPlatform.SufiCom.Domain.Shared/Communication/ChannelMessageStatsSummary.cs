using SufiChain.SufiPlatform.SufiCom.Notifications;

namespace SufiChain.SufiPlatform.SufiCom.Communication;

/// <summary>
/// Aggregated statistics for a channel over a date window.
/// </summary>
public class ChannelMessageStatsSummary
{
    public NotificationChannels Channel { get; set; }

    public long SentCount { get; set; }

    public long DeliveredCount { get; set; }

    public long FailedCount { get; set; }

    public long SkippedCount { get; set; }
}
