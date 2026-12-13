namespace SufiChain.SufiPlatform.SufiFinance.Invoicing;

public static class SufiFinanceInvoicingErrorCodes
{
    public const string Namespace = "SufiFinance.Invoicing";
    public const string InvoiceNotEditable = Namespace + ":InvoiceNotEditable";
    public const string InvoiceNotPayable = Namespace + ":InvoiceNotPayable";
    public const string InvoiceAlreadyPaid = Namespace + ":InvoiceAlreadyPaid";
    public const string InvoiceHasNoLines = Namespace + ":InvoiceHasNoLines";
    public const string InvalidLineAmount = Namespace + ":InvalidLineAmount";
    public const string FxRateUnavailable = Namespace + ":FxRateUnavailable";
    public const string PaymentMismatch = Namespace + ":PaymentMismatch";
    public const string PaymentAttemptConflict = Namespace + ":PaymentAttemptConflict";
    public const string InvoiceNotExpired = Namespace + ":InvoiceNotExpired";
}
