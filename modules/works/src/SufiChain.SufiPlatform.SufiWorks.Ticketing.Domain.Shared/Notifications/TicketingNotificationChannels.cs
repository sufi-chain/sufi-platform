namespace SufiChain.SufiPlatform.SufiWorks.Ticketing.Notifications;

/// <summary>
/// Channel flags for ticket notifications. Values align with
/// <c>SufiChain.SufiPlatform.SufiCom.Notifications.NotificationChannels</c>.
/// </summary>
[Flags]
public enum TicketingNotificationChannels
{
    None = 0,
    InApp = 1,
    Email = 2,
    Sms = 4,
    Voice = 8
}
