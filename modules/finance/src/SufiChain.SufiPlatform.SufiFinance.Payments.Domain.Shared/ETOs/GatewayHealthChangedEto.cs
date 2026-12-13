using SufiChain.SufiPlatform.EventBus;
using Volo.Abp.EventBus;

namespace SufiChain.SufiPlatform.SufiFinance.Payments.ETOs;

[Serializable]
[EventName("SufiFinance.Payment.GatewayHealthChanged")]
public class GatewayHealthChangedEto : SufiIntegrationEto
{
    public Guid GatewayConfigId { get; set; }
    public string ProviderKey { get; set; } = string.Empty;
    public bool IsHealthy { get; set; }
}
