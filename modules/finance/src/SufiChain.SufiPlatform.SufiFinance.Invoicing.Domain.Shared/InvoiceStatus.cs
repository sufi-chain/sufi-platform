namespace SufiChain.SufiPlatform.SufiFinance.Invoicing;

public enum InvoiceStatus
{
    Draft = 0,
    Pending = 1,
    WaitingForPayment = 2,
    Paid = 3,
    Cancelled = 4,
    Expired = 5,
    PartiallyPaid = 6
}
