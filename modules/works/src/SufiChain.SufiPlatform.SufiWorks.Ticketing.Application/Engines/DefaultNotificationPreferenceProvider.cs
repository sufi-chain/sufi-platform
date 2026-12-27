using SufiChain.SufiPlatform.SufiWorks.Ticketing.Notifications;
using SufiChain.SufiPlatform.SufiCom.Notifications;
using Volo.Abp.DependencyInjection;

namespace SufiChain.SufiPlatform.SufiWorks.Ticketing.Engines;

/// <summary>
/// Hardcoded fallback preference provider when no DB row exists.
/// </summary>
[Dependency(TryRegister = true)]
public class DefaultNotificationPreferenceProvider : INotificationPreferenceProvider, ITransientDependency
{
    public virtual Task<NotificationChannels> GetChannelsAsync(
        string eventName,
        Guid? projectId = null,
        CancellationToken cancellationToken = default)
    {
        var channels = NotificationChannelMapper.ToFramework(
            TicketingNotificationDefaultChannels.GetForEvent(eventName));

        return Task.FromResult(channels);
    }
}
