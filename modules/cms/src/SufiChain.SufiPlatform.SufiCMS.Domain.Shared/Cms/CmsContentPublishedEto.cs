using SufiChain.SufiPlatform.EventBus;
using Volo.Abp.EventBus;

namespace SufiChain.SufiPlatform.SufiCMS;

[Serializable]
[EventName("SufiCMS.Page.Published")]
public class CMSContentPublishedEto : SufiIntegrationEto
{
    public Guid PageId { get; set; }
    public PageKind Kind { get; set; }
    public string Slug { get; set; } = string.Empty;
    public string? Culture { get; set; }
    public string? PublishedHash { get; set; }
}
