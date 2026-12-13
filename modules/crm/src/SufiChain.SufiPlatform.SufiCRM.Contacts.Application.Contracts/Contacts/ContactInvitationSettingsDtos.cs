namespace SufiChain.SufiPlatform.SufiCRM.Contacts.Contacts;

/// <summary>
/// Tenant invitation configuration for CRM contact onboarding via LiveChat.
/// </summary>
public class ContactInvitationSettingsDto
{
    public bool Enabled { get; set; } = true;

    public string Channels { get; set; } = "Email";

    /// <summary>
    /// All invitation channels with availability based on configured providers/features.
    /// </summary>
    public List<InvitationChannelOptionDto> AvailableChannels { get; set; } = new();

    public int ExpirationDays { get; set; }

    /// <summary>
    /// Fallback template key used when a channel has no explicit mapping.
    /// </summary>
    public string TemplateName { get; set; } = "CRM.Contacts.Invitation";

    /// <summary>
    /// Per-channel template keys (Email, Sms, Voice, InApp).
    /// </summary>
    public Dictionary<string, string> ChannelTemplates { get; set; } = new(StringComparer.OrdinalIgnoreCase);

    public string AcceptUrlTemplate { get; set; } =
        "/support/chat?embedToken={EmbedToken}&invitation={InvitationToken}";

    public Guid? HelpDeskProjectId { get; set; }

    public Guid? LiveChatInboxId { get; set; }

    public ContactInvitationOnboardingInboxDto? OnboardingInbox { get; set; }

    public string? EmbedToken { get; set; }

    public string? PublicChatUrlTemplate { get; set; }
}

/// <summary>
/// A notification channel option for invitation settings UI.
/// </summary>
public class InvitationChannelOptionDto
{
    /// <summary>
    /// Channel name matching <c>NotificationChannels</c> flag names (Email, Sms, Voice, InApp).
    /// </summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// Whether a provider/feature is configured so this channel can be selected.
    /// </summary>
    public bool IsAvailable { get; set; }
}

public class UpdateContactInvitationSettingsDto
{
    public bool Enabled { get; set; } = true;

    public string Channels { get; set; } = "Email";

    public int ExpirationDays { get; set; }

    /// <summary>
    /// Fallback template key used when a channel has no explicit mapping.
    /// </summary>
    public string TemplateName { get; set; } = "CRM.Contacts.Invitation";

    /// <summary>
    /// Per-channel template keys (Email, Sms, Voice, InApp).
    /// </summary>
    public Dictionary<string, string> ChannelTemplates { get; set; } = new(StringComparer.OrdinalIgnoreCase);

    public string AcceptUrlTemplate { get; set; } =
        "/support/chat?embedToken={EmbedToken}&invitation={InvitationToken}";

    /// <summary>
    /// HelpDesk project that owns the onboarding LiveChat inbox.
    /// </summary>
    public Guid? HelpDeskProjectId { get; set; }

    /// <summary>
    /// Bound LiveChat inbox used for invitation accept links.
    /// </summary>
    public Guid? LiveChatInboxId { get; set; }
}
