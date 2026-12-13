namespace SufiChain.SufiPlatform.SufiCom.Inbox;

/// <summary>
/// Constants for inbox notifications.
/// </summary>
public static class InboxNotificationConsts
{
    /// <summary>
    /// Maximum notification title length
    /// </summary>
    public const int MaxTitleLength = 256;

    /// <summary>
    /// Maximum notification body length
    /// </summary>
    public const int MaxBodyLength = 4000;

    /// <summary>
    /// Maximum category name length
    /// </summary>
    public const int MaxCategoryLength = 128;

    /// <summary>
    /// Maximum source (publishing module) name length
    /// </summary>
    public const int MaxSourceLength = 128;

    /// <summary>
    /// Maximum navigation URL length
    /// </summary>
    public const int MaxUrlLength = 1024;

    /// <summary>
    /// Tags-management entity type used to link category tags to notifications
    /// </summary>
    public const string TagEntityType = "SufiCom.InboxNotification";

    /// <summary>
    /// Tags-management scope used for inbox notification category tags
    /// </summary>
    public const string TagScope = "SufiCom.Inbox";

    /// <summary>
    /// Default inbox notification retention days
    /// </summary>
    public const int DefaultRetentionDays = 90;

    /// <summary>
    /// Conventional endpoint route for the inbox SignalR hub
    /// </summary>
    public const string HubRoute = "/signalr-hubs/suficom/inbox";

    public const string HubAuthorizationPolicy = "SufiCom.Inbox.Hub";

    /// <summary>
    /// SignalR client method invoked when a new notification arrives
    /// </summary>
    public const string ClientEventNotificationReceived = "NotificationReceived";

    /// <summary>
    /// SignalR client method invoked when the unread count changes
    /// </summary>
    public const string ClientEventUnreadCountChanged = "UnreadCountChanged";
}
