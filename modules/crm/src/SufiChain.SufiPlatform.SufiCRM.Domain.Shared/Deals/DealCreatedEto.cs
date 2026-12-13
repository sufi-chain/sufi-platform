using SufiChain.SufiPlatform.EventBus;
using Volo.Abp.EventBus;

namespace SufiChain.SufiPlatform.SufiCRM.Deals;

[Serializable]
[EventName("SufiChain.SufiPlatform.SufiCRM.Deal.Created")]
public class DealCreatedEto : SufiIntegrationEto
{
    public Guid DealId { get; set; }
    public string Title { get; set; } = string.Empty;
    public Guid? CompanyId { get; set; }
    public Guid PipelineId { get; set; }
    public Guid StageId { get; set; }
}
