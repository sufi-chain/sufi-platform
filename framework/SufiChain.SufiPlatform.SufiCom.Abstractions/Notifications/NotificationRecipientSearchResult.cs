namespace SufiChain.SufiPlatform.SufiCom.Notifications;

public class NotificationRecipientSearchResult
{
    public long TotalCount { get; set; }

    public List<NotificationRecipientHit> Items { get; set; } = new();
}
