using SufiChain.SufiPlatform.EventBus;
using Volo.Abp.EventBus;

namespace SufiChain.SufiPlatform.SufiCRM.Deals;

[Serializable]
[EventName("SufiChain.SufiPlatform.SufiCRM.Deal.StageChanged")]
public class DealStageChangedEto : SufiIntegrationEto
{
    public Guid DealId { get; set; }
    public Guid PipelineId { get; set; }
    public Guid FromStageId { get; set; }
    public Guid ToStageId { get; set; }
}
