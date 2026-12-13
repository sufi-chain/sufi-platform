using SufiChain.SufiPlatform.EventBus;
using Volo.Abp.EventBus;

namespace SufiChain.SufiPlatform.SufiCRM.Contacts;

[Serializable]
[EventName("SufiChain.SufiPlatform.SufiCRM.Contacts.Invitation.Requested")]
public class ContactInvitationRequestedEto : SufiIntegrationEto
{
    public Guid ContactId { get; set; }
    public string InvitationToken { get; set; } = string.Empty;
    public string InvitationUrl { get; set; } = string.Empty;
    public string? Email { get; set; }
    public string? PhoneNumber { get; set; }
    public string? FirstName { get; set; }
    public string? Surname { get; set; }
}
