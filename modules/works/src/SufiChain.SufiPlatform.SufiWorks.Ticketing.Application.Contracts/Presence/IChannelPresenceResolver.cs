namespace SufiChain.SufiPlatform.SufiWorks.Ticketing.Presence;

/// <summary>
/// Resolves user ids that are effectively online across other presence channels
/// (e.g. LiveChat operator presence). Decouples Ticketing assignment from any other
/// channel's persistence: the default <c>NullChannelPresenceResolver</c> returns an
/// empty list, and a host that installs another channel replaces it via
/// <c>[Dependency(ReplaceServices = true)]</c>.
/// </summary>
public interface IChannelPresenceResolver
{
    /// <summary>
    /// Returns the subset of <paramref name="candidateUserIds"/> that are effectively
    /// online right now in another channel. Stale heartbeats are excluded by the
    /// underlying channel. Returns an empty list when no other channel is installed.
    /// </summary>
    Task<List<Guid>> GetOnlineUserIdsAsync(
        IReadOnlyCollection<Guid> candidateUserIds,
        CancellationToken cancellationToken = default);
}
