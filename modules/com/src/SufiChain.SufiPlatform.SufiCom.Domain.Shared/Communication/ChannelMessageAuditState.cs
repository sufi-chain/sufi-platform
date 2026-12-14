namespace SufiChain.SufiPlatform.SufiCom.Communication;

/// <summary>
/// Delivery lifecycle state for a channel message audit row.
/// </summary>
public enum ChannelMessageAuditState
{
    Queued = 0,
    Rendering = 1,
    Sending = 2,
    Sent = 3,
    Delivered = 4,
    Failed = 5,
    Skipped = 6,
    Expired = 7
}
