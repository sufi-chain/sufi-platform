using Volo.Abp.EventBus;

namespace SufiChain.SufiPlatform.SufiCom.Notifications;

/// <summary>
/// Asks Chat to deliver one already-rendered body into an existing Telegram thread.
/// Chat skips the send when that thread does not exist.
/// </summary>
[Serializable]
[EventName("Sufi.Communication.SendTelegramNotification")]
public class SendTelegramNotificationEto : NotificationMessageEto
{
    public Guid ContactId { get; set; }

    public string TelegramUserId { get; set; } = string.Empty;

    public string? DisplayName { get; set; }

    /// <summary>Rendered message body. Chat does not render the template again.</summary>
    public string Body { get; set; } = string.Empty;

    public string? TemplateName { get; set; }
}
