namespace SufiChain.SufiPlatform.SufiCom.Notifications;

/// <summary>
/// Channel flags selected for a notification. Combinable (e.g. <c>InApp | Email</c>).
/// </summary>
[Flags]
public enum NotificationChannels
{
    None = 0,
    InApp = 1,
    Email = 2,
    Sms = 4,
    Voice = 8,

    /// <summary>
    /// Existing Telegram chat thread. The composer publishes this on its own event.
    /// The notification envelope publisher does not fan it out.
    /// </summary>
    Telegram = 16
}
