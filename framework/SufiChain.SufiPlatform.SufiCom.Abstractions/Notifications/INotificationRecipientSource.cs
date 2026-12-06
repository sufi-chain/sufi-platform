namespace SufiChain.SufiPlatform.SufiCom.Notifications;

/// <summary>
/// A product module (CRM contacts, for example) that can fill composer recipients.
/// SufiCom does not reference that module. The module registers an implementation.
/// </summary>
public interface INotificationRecipientSource
{
    /// <summary>Stable source id, for example <c>crm-contacts</c>.</summary>
    string Name { get; }

    Task<bool> IsAvailableAsync(CancellationToken cancellationToken = default);

    Task<NotificationRecipientSearchResult> SearchAsync(
        NotificationRecipientSearchInput input,
        CancellationToken cancellationToken = default);
}
