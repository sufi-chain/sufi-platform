using SufiChain.SufiPlatform.EventBus;
using Volo.Abp.EventBus;

namespace SufiChain.SufiPlatform.SufiFinance.ExchangeRates.ETOs;

[Serializable, EventName("SufiFinance.ExchangeRate.Updated")]
public class ExchangeRateUpdatedEto : SufiIntegrationEto
{
    public Guid ExchangeRateId { get; set; }
    public string FromCurrency { get; set; } = string.Empty;
    public string ToCurrency { get; set; } = string.Empty;
    public decimal Rate { get; set; }
    public string ProviderKey { get; set; } = string.Empty;
    public DateTime ObservedAt { get; set; }
    public DateTime ExpiresAt { get; set; }
    public bool IsManual { get; set; }
}
