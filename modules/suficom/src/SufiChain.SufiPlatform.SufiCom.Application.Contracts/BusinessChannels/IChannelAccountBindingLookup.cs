namespace SufiChain.SufiPlatform.SufiCom.BusinessChannels;

/// <summary>
/// In-process lookup. One external account belongs to one enabled channel.
/// Not an HTTP API and not a client proxy.
/// </summary>
public interface IChannelAccountBindingLookup
{
    Task<ChannelAccountBinding?> FindAsync(
        ChannelConnectorType connectorType,
        string externalAccountKey,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// The one enabled channel bound to this connector type. Null when there is none or more than one.
    /// </summary>
    Task<ChannelAccountBinding?> FindSingleEnabledAsync(
        ChannelConnectorType connectorType,
        CancellationToken cancellationToken = default);
}

public class ChannelAccountBinding
{
    public Guid ChannelId { get; set; }

    public string ChannelName { get; set; } = string.Empty;

    public Guid? QueueId { get; set; }

    public bool IsEnabled { get; set; }
}
