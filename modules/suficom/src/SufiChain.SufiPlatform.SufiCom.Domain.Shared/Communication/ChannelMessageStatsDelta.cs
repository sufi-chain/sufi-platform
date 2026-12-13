namespace SufiChain.SufiPlatform.SufiCom.Communication;

/// <summary>
/// Increment deltas applied to a daily channel statistics bucket.
/// </summary>
public class ChannelMessageStatsDelta
{
    public long SentCount { get; set; }

    public long DeliveredCount { get; set; }

    public long FailedCount { get; set; }

    public long SkippedCount { get; set; }

    public static ChannelMessageStatsDelta ForState(ChannelMessageAuditState state) => state switch
    {
        ChannelMessageAuditState.Sent => new ChannelMessageStatsDelta { SentCount = 1 },
        ChannelMessageAuditState.Delivered => new ChannelMessageStatsDelta { DeliveredCount = 1 },
        ChannelMessageAuditState.Failed => new ChannelMessageStatsDelta { FailedCount = 1 },
        ChannelMessageAuditState.Skipped => new ChannelMessageStatsDelta { SkippedCount = 1 },
        _ => new ChannelMessageStatsDelta()
    };
}
