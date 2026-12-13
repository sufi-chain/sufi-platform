using SufiChain.SufiPlatform.EventBus;
using Volo.Abp.EventBus;

namespace SufiChain.SufiPlatform.SufiCRM.Contacts;

[Serializable]
[EventName("Contacts.Onboarding.Failed")]
public class ContactOnboardingFailedEto : SufiIntegrationEto
{
    public Guid ContactId { get; set; }
    public string Reason { get; set; } = string.Empty;
}
