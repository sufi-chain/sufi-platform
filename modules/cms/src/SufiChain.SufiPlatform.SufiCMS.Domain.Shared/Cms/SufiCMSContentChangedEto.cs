using SufiChain.SufiPlatform.EventBus;
using Volo.Abp.EventBus;

namespace SufiChain.SufiPlatform.SufiCMS;

[Serializable]
[EventName("SufiCMS.ContentChanged")]
public class SufiCMSContentChangedEto : SufiIntegrationEto
{
    public Guid? PageId { get; set; }
    public string? Culture { get; set; }
    public List<string> Buckets { get; set; } = new();
}
