namespace SufiChain.SufiPlatform.SufiCRM.Contacts.Onboarding;

/// <summary>
/// Contact context resolved from an invitation token for LiveChat onboarding sessions.
/// </summary>
public class ContactOnboardingBridgeContextDto
{
    public Guid ContactId { get; set; }

    public Guid? TenantId { get; set; }

    public string DisplayName { get; set; } = string.Empty;

    public string? FirstName { get; set; }

    public string? Surname { get; set; }

    public string? Category { get; set; }

    public string? PhoneNumber { get; set; }

    public string? TenantName { get; set; }

    public string InvitationToken { get; set; } = string.Empty;
}
