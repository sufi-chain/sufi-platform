using SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;
using SufiChain.SufiPlatform.SufiFinance.Invoicing.Hooshvare;

namespace SufiChain.SufiPlatform.SufiFinance.Invoicing.Data;

public static class InvoiceOpsHooshvareSeedTexts
{
    private const string SystemPrompt = """
        You are the Invoice Ops assistant. You only list and read invoices.
        Use finance.list_invoices and finance.get_invoice.
        Never issue, cancel, pay, or approve invoices, and never start billing.
        """;

    public static HooshvareSeedTexts Texts { get; } = new()
    {
        DisplayName = Localized("Invoice Ops", "عملیات فاکتور", "عمليات الفواتير", "Operaciones de facturas"),
        SystemPrompt = Localized(SystemPrompt, SystemPrompt, SystemPrompt, SystemPrompt),
        Shortcuts = new Dictionary<string, IReadOnlyDictionary<string, string>>(StringComparer.OrdinalIgnoreCase)
        {
            [InvoiceOpsHooshvareKeys.Shortcuts.ExplainInvoice] = Localized("Explain the selected invoice", "فاکتور انتخاب‌شده را توضیح بده", "اشرح الفاتورة المحددة", "Explica la factura seleccionada"),
            [InvoiceOpsHooshvareKeys.Shortcuts.ListInvoices] = Localized("List invoices", "فاکتورها را فهرست کن", "اعرض الفواتير", "Lista las facturas")
        }
    };

    private static IReadOnlyDictionary<string, string> Localized(string en, string fa, string ar, string es) =>
        new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase) { ["en"] = en, ["fa"] = fa, ["ar"] = ar, ["es"] = es };
}
