namespace SufiChain.SufiPlatform.SufiFinance.Invoicing.Hooshvare;

public static class InvoiceOpsHooshvareKeys
{
    public const string Key = "SufiFinance:InvoiceOps";
    public const string LocalizationResourceName = "SufiFinance";
    public const int EntityVersion = 1;

    public static class Tools
    {
        public const string ListInvoices = "finance.list_invoices";
        public const string GetInvoice = "finance.get_invoice";
    }

    public static class Context
    {
        public const string InvoiceId = "invoiceId";
        public const string Status = "status";
    }

    public static class Shortcuts
    {
        public const string ExplainInvoice = "ExplainInvoice";
        public const string ListInvoices = "ListInvoices";
    }
}
