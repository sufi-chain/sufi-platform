using SufiChain.SufiPlatform.EventBus;
using Volo.Abp.EventBus;

namespace SufiChain.SufiPlatform.SufiFinance.Invoicing.ETOs;

[Serializable, EventName("SufiFinance.Invoice.Created")]
public class InvoiceCreatedEto : SufiIntegrationEto
{
    public Guid InvoiceId { get; set; }
    public string InvoiceNumber { get; set; } = string.Empty;
    public decimal TotalAmount { get; set; }
    public string CurrencyCode { get; set; } = string.Empty;
    public Guid CustomerUserId { get; set; }
    // VAT frozen at issue (D10)
    public bool VatEnabledAtIssue { get; set; }
    public decimal VatPercentAtIssue { get; set; }
}

[Serializable, EventName("SufiFinance.Invoice.RefundRequested")]
public class InvoiceRefundRequestedEto : SufiIntegrationEto
{
    public Guid InvoiceId { get; set; }
    public Guid? RefundRequestId { get; set; }
    public string? Reason { get; set; }
}

[Serializable, EventName("SufiFinance.Invoice.Paid")]
public class InvoicePaidEto : SufiIntegrationEto
{
    public Guid InvoiceId { get; set; }
    public Guid? PaymentRequestId { get; set; }
    public decimal PaidAmount { get; set; }
    public string CurrencyCode { get; set; } = string.Empty;
    public InvoicePaymentMethod PaymentMethod { get; set; }

    /// <summary>
    /// Copy of the invoice external reference. SaaS subscription invoices use the
    /// <c>SufiSaas:Subscription:</c> prefix. Other values are not subscription payments.
    /// </summary>
    public string? ExternalReference { get; set; }
}

[Serializable, EventName("SufiFinance.Invoice.Cancelled")]
public class InvoiceCancelledEto : SufiIntegrationEto
{
    public Guid InvoiceId { get; set; }
    public string Reason { get; set; } = string.Empty;
}

[Serializable, EventName("SufiFinance.Invoice.Expired")]
public class InvoiceExpiredEto : SufiIntegrationEto
{
    public Guid InvoiceId { get; set; }
}
