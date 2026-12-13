using System;
using System.ComponentModel.DataAnnotations;

namespace SufiChain.SufiPlatform.SufiCom.Notifications;

/// <summary>
/// A single composer recipient. Populate the fields relevant to the selected channels;
/// the publisher silently drops channels that lack a resolvable address for a recipient.
/// </summary>
public class NotificationRecipientInput
{
    /// <summary>Target user id (InApp channel). Accepts a Guid string for manual entry.</summary>
    public Guid? UserId { get; set; }

    /// <summary>Target email address. Required only when the Email channel is selected.</summary>
    [StringLength(256)]
    public string? Email { get; set; }

    /// <summary>Target phone number, E.164 (Sms + Voice channels).</summary>
    [StringLength(32)]
    public string? PhoneNumber { get; set; }

    /// <summary>Optional display name used only for UI feedback / logs.</summary>
    [StringLength(128)]
    public string? DisplayName { get; set; }

    /// <summary>CRM contact that filled this row, when the source was CRM.</summary>
    public Guid? ContactId { get; set; }

    /// <summary>Linked Telegram user id. Delivery still needs an existing chat thread.</summary>
    [StringLength(32)]
    public string? TelegramUserId { get; set; }

    [StringLength(128)]
    public string? FirstName { get; set; }

    [StringLength(128)]
    public string? Surname { get; set; }
}
