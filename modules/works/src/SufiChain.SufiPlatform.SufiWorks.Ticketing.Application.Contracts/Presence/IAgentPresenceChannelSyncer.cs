using SufiChain.SufiPlatform.SufiWorks.Ticketing.Agents;

namespace SufiChain.SufiPlatform.SufiWorks.Ticketing.Presence;

/// <summary>
/// Optional host-provided sync from Ticketing agent presence to another installed
/// operator channel, such as LiveChat. The default implementation is a no-op so
/// Ticketing remains installable without that channel.
/// </summary>
public interface IAgentPresenceChannelSyncer
{
    Task SyncStatusAsync(
        Guid userId,
        AgentPresenceStatus status,
        CancellationToken cancellationToken = default);

    Task SyncHeartbeatAsync(
        Guid userId,
        CancellationToken cancellationToken = default);
}
