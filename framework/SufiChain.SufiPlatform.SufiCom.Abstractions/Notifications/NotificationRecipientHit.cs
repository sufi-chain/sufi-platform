namespace SufiChain.SufiPlatform.SufiCom.Notifications;

/// <summary>
/// One row a recipient source offers to the composer.
/// </summary>
public class NotificationRecipientHit
{
    public Guid? ContactId { get; set; }

    public Guid? UserId { get; set; }

    public string? Email { get; set; }

    public string? PhoneNumber { get; set; }

    public string? DisplayName { get; set; }

    public string? FirstName { get; set; }

    public string? Surname { get; set; }

    /// <summary>
    /// Present when a Telegram sender has been linked. Delivery still requires an existing chat thread.
    /// </summary>
    public string? TelegramUserId { get; set; }

    public bool HasTelegram => !string.IsNullOrWhiteSpace(TelegramUserId);
}
