using SufiChain.SufiPlatform.EventBus;
using Volo.Abp.EventBus;

namespace SufiChain.SufiPlatform.SufiFinance.Payments.ETOs;

[Serializable]
[EventName("SufiFinance.Payment.RefundRequested")]
public class PaymentRefundRequestedEto : SufiIntegrationEto
{
    public Guid PaymentRequestId { get; set; }
    public long TrackingNumber { get; set; }
    public decimal Amount { get; set; }
    public string CurrencyCode { get; set; } = string.Empty;
    public string ProviderKey { get; set; } = string.Empty;
    public string? LinkedEntityType { get; set; }
    public Guid? LinkedEntityId { get; set; }
    public Guid? PayerUserId { get; set; }
    public string Reason { get; set; } = string.Empty;
}
