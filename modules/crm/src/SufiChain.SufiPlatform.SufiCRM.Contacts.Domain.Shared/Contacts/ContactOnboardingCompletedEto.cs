using SufiChain.SufiPlatform.EventBus;
using Volo.Abp.EventBus;

namespace SufiChain.SufiPlatform.SufiCRM.Contacts;

[Serializable]
[EventName("SufiChain.SufiPlatform.SufiCRM.Contacts.Onboarding.Completed")]
public class ContactOnboardingCompletedEto : SufiIntegrationEto
{
    public Guid ContactId { get; set; }
    public Guid UserId { get; set; }
    public Guid SessionId { get; set; }
}
