using SufiChain.SufiPlatform.SufiWorks.Ticketing.Presence;
using Volo.Abp.DependencyInjection;

namespace SufiChain.SufiPlatform.SufiWorks.Ticketing.Presence;

/// <summary>
/// Default <see cref="IChannelPresenceResolver"/>. Returns no online users so the
/// assignment engine degrades gracefully when no other presence channel is installed.
/// A host that installs another channel (e.g. LiveChat) replaces this via
/// <c>[Dependency(ReplaceServices = true)]</c> with an implementation backed by that
/// channel's presence service.
/// </summary>
public class NullChannelPresenceResolver : IChannelPresenceResolver, ITransientDependency
{
    public Task<List<Guid>> GetOnlineUserIdsAsync(
        IReadOnlyCollection<Guid> candidateUserIds,
        CancellationToken cancellationToken = default)
    {
        return Task.FromResult(new List<Guid>());
    }
}
