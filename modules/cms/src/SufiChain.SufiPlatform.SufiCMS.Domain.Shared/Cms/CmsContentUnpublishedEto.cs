using SufiChain.SufiPlatform.EventBus;
using Volo.Abp.EventBus;

namespace SufiChain.SufiPlatform.SufiCMS;

[Serializable]
[EventName("SufiCMS.Page.Unpublished")]
public class CMSContentUnpublishedEto : SufiIntegrationEto
{
    public Guid PageId { get; set; }
    public PageKind Kind { get; set; }
    public string Slug { get; set; } = string.Empty;
}
