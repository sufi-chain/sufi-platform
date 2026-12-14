using System;

namespace SufiChain.SufiPlatform.SufiCom.Notifications;

/// <summary>
/// Result of a composed send. The correlation id groups the fan-out across channels.
/// </summary>
public class SendNotificationResultDto
{
    /// <summary>Correlation id shared by every channel ETO produced from this send.</summary>
    public Guid NotificationId { get; set; }

    /// <summary>Channels that were actually published (after address resolution).</summary>
    public NotificationChannels PublishedChannels { get; set; }

    /// <summary>Number of InApp recipient rows queued.</summary>
    public int InAppRecipientCount { get; set; }

    /// <summary>Number of distinct email addresses queued.</summary>
    public int EmailRecipientCount { get; set; }

    /// <summary>Number of distinct phone numbers queued for SMS.</summary>
    public int SmsRecipientCount { get; set; }

    /// <summary>Number of distinct phone numbers queued for voice.</summary>
    public int VoiceRecipientCount { get; set; }

    /// <summary>Telegram recipients that were handed to Chat. Chat may still skip a missing thread.</summary>
    public int TelegramRecipientCount { get; set; }

    /// <summary>True when the request targeted all tenant users for the InApp channel.</summary>
    public bool ToAllUsers { get; set; }
}
