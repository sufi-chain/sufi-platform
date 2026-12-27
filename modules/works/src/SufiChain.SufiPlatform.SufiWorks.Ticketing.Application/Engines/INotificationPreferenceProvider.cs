using SufiChain.SufiPlatform.SufiCom.Notifications;

namespace SufiChain.SufiPlatform.SufiWorks.Ticketing.Engines;

/// <summary>
/// Resolves the set of <see cref="NotificationChannels"/> enabled for a ticket event.
/// The default implementation returns a hardcoded MVP matrix (InApp + Email for all
/// events; SMS/Voice off). A DB-backed implementation backed by the
/// <c>NotificationPreference</c> entity replaces this via
/// <c>[Dependency(ReplaceServices = true)]</c>.
/// </summary>
public interface INotificationPreferenceProvider
{
    Task<NotificationChannels> GetChannelsAsync(
        string eventName,
        Guid? projectId = null,
        CancellationToken cancellationToken = default);
}
