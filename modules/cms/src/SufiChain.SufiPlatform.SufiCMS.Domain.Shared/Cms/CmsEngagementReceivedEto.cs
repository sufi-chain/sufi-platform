using SufiChain.SufiPlatform.EventBus;
using Volo.Abp.EventBus;

namespace SufiChain.SufiPlatform.SufiCMS;

[Serializable]
[EventName("SufiCMS.Engagement.Received")]
public class CMSEngagementReceivedEto : SufiIntegrationEto
{
    public Guid PageId { get; set; }
}
