using SufiChain.SufiPlatform.EventBus;
using Volo.Abp.EventBus;

namespace SufiChain.SufiPlatform.SufiCRM.Contacts;

[Serializable]
[EventName("SufiChain.SufiPlatform.SufiCRM.Contacts.Contact.Created")]
public class ContactCreatedEto : SufiIntegrationEto
{
    public Guid ContactId { get; set; }
    public string DisplayName { get; set; } = string.Empty;
    public string? Email { get; set; }
    public string? PhoneNumber { get; set; }
    public string? Category { get; set; }
}
