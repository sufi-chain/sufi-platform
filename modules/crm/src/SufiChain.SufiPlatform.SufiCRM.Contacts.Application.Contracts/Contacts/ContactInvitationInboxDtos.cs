namespace SufiChain.SufiPlatform.SufiCRM.Contacts.Contacts;

/// <summary>
/// CRM-facing read model of the bound onboarding LiveChat inbox
/// (mapped from HelpDesk LiveChat contracts in Application).
/// </summary>
public class ContactInvitationOnboardingInboxDto
{
    public Guid Id { get; set; }

    public Guid ProjectId { get; set; }

    public string Name { get; set; } = string.Empty;

    public string Slug { get; set; } = string.Empty;

    public bool IsActive { get; set; }

    public string EmbedToken { get; set; } = string.Empty;
}
