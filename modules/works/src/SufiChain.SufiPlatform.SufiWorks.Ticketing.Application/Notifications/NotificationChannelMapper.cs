using SufiChain.SufiPlatform.SufiCom.Notifications;

namespace SufiChain.SufiPlatform.SufiWorks.Ticketing.Notifications;

internal static class NotificationChannelMapper
{
    public static NotificationChannels ToFramework(TicketingNotificationChannels channels)
    {
        return (NotificationChannels)(int)channels;
    }

    public static TicketingNotificationChannels ToTicketing(NotificationChannels channels)
    {
        return (TicketingNotificationChannels)(int)channels;
    }
}
