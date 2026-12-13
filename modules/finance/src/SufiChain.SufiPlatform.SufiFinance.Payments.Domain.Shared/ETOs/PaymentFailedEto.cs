using SufiChain.SufiPlatform.EventBus;
using Volo.Abp.EventBus;

namespace SufiChain.SufiPlatform.SufiFinance.Payments.ETOs;

[Serializable]
[EventName("SufiFinance.Payment.Failed")]
public class PaymentFailedEto : SufiIntegrationEto
{
    public Guid PaymentRequestId { get; set; }
    public long TrackingNumber { get; set; }
    public decimal Amount { get; set; }
    public string CurrencyCode { get; set; } = string.Empty;
    public string ProviderKey { get; set; } = string.Empty;
    public string? LinkedEntityType { get; set; }
    public Guid? LinkedEntityId { get; set; }
    public Guid? PayerUserId { get; set; }
    public string FailureReason { get; set; } = string.Empty;
    public bool IsExpired { get; set; }
}
