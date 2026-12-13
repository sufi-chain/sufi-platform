using SufiChain.SufiPlatform.EventBus;
using Volo.Abp.EventBus;

namespace SufiChain.SufiPlatform.SufiCMS.Delivery;

/// <summary>
/// Asks every host that caches the public custom-domain map to drop that entry.
/// A tenant database write is invisible to the other processes until they receive this event.
/// </summary>
[Serializable]
[EventName("SufiChain.SufiPlatform.SufiCMS.PublicHostMapInvalidated")]
public class CmsPublicHostMapInvalidatedEto : SufiIntegrationEto
{
    public string Host { get; set; } = string.Empty;
}
