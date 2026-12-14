namespace SufiChain.SufiPlatform.SufiCom.Notifications;

/// <summary>
/// Composer search against one registered <see cref="INotificationRecipientSource"/>.
/// </summary>
public class SearchNotificationRecipientsInput : NotificationRecipientSearchInput
{
    public string SourceName { get; set; } = string.Empty;
}
