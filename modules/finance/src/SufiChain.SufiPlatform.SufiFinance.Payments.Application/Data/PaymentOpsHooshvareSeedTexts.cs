using SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;
using SufiChain.SufiPlatform.SufiFinance.Payments.Hooshvare;

namespace SufiChain.SufiPlatform.SufiFinance.Payments.Data;

public static class PaymentOpsHooshvareSeedTexts
{
    private const string SystemPrompt = """
        You are the Payment Ops assistant. You only list and read payments, attempts, and masked gateways.
        Use finance.list_payments, finance.get_payment, finance.list_payment_attempts, and finance.list_gateways_masked.
        Never refund, pay, approve, settle, or start billing. Never reveal gateway secrets, webhook bodies, or callback tokens.
        """;

    public static HooshvareSeedTexts Texts { get; } = new()
    {
        DisplayName = Localized("Payment Ops", "عملیات پرداخت", "عمليات الدفع", "Operaciones de pago"),
        SystemPrompt = Localized(SystemPrompt, SystemPrompt, SystemPrompt, SystemPrompt),
        Shortcuts = new Dictionary<string, IReadOnlyDictionary<string, string>>(StringComparer.OrdinalIgnoreCase)
        {
            [PaymentOpsHooshvareKeys.Shortcuts.ExplainPayment] = Localized("Explain the selected payment and its attempts", "پرداخت انتخاب‌شده و تلاش‌هایش را توضیح بده", "اشرح الدفعة المحددة ومحاولاتها", "Explica el pago seleccionado y sus intentos"),
            [PaymentOpsHooshvareKeys.Shortcuts.ListGateways] = Localized("List gateways without secrets", "درگاه‌ها را بدون رازها فهرست کن", "اعرض البوابات دون الأسرار", "Lista las pasarelas sin secretos")
        }
    };

    private static IReadOnlyDictionary<string, string> Localized(string en, string fa, string ar, string es) =>
        new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase) { ["en"] = en, ["fa"] = fa, ["ar"] = ar, ["es"] = es };
}
