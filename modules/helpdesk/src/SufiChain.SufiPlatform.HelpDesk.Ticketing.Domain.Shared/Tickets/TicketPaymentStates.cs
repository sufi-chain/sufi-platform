namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Tickets;

/// <summary>
/// Payment marker stored on the ticket's existing ExtraProperties bag.
/// The Finance invoice keeps the external reference. No ticket column is added.
/// </summary>
public static class TicketPaymentProperties
{
    public const string State = "HelpDesk.Payment.State";
    public const string InvoiceId = "HelpDesk.Payment.InvoiceId";
    public const string ExternalReference = "HelpDesk.Payment.ExternalReference";
    public const string PaymentRequestId = "HelpDesk.Payment.PaymentRequestId";
    public const string CurrencyCode = "HelpDesk.Payment.CurrencyCode";
    public const string DeferredPaidEventId = "HelpDesk.Payment.DeferredPaidEventId";
    public const string DeferredPaidInvoiceId = "HelpDesk.Payment.DeferredPaidInvoiceId";
    public const string DeferredPaidReference = "HelpDesk.Payment.DeferredPaidReference";
    public const string DeferredPaidAmount = "HelpDesk.Payment.DeferredPaidAmount";
    public const string DeferredPaidCurrency = "HelpDesk.Payment.DeferredPaidCurrency";
    public const string DeferredPaidOccurredAt = "HelpDesk.Payment.DeferredPaidOccurredAt";
    public const string DeferredPaidPaymentRequestId = "HelpDesk.Payment.DeferredPaidPaymentRequestId";
    public const string DeferredRefunds = "HelpDesk.Payment.DeferredRefunds";
    public const string DeferredRefundEventId = "HelpDesk.Payment.DeferredRefundEventId";
    public const string DeferredRefundInvoiceId = "HelpDesk.Payment.DeferredRefundInvoiceId";
    public const string DeferredRefundReference = "HelpDesk.Payment.DeferredRefundReference";
    public const string DeferredRefundAmount = "HelpDesk.Payment.DeferredRefundAmount";
    public const string DeferredRefundCurrency = "HelpDesk.Payment.DeferredRefundCurrency";
    public const string DeferredRefundOccurredAt = "HelpDesk.Payment.DeferredRefundOccurredAt";
    public const string DeferredRefundPaymentRequestId = "HelpDesk.Payment.DeferredRefundPaymentRequestId";
}

public static class TicketPaymentStates
{
    public const string Paid = "Paid";
    public const string Refunded = "Refunded";
}
