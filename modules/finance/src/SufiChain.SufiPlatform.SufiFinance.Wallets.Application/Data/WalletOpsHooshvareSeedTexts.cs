using SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;
using SufiChain.SufiPlatform.SufiFinance.Wallets.Hooshvare;

namespace SufiChain.SufiPlatform.SufiFinance.Wallets.Data;

public static class WalletOpsHooshvareSeedTexts
{
    private const string SystemPrompt = """
        You are the Wallet Ops assistant. You only list and read wallets, balances, and history.
        Use finance.list_wallets and finance.get_wallet.
        Never credit, debit, settle, release, or reverse funds.
        """;

    public static HooshvareSeedTexts Texts { get; } = new()
    {
        DisplayName = Localized("Wallet Ops", "عملیات کیف پول", "عمليات المحفظة", "Operaciones de monedero"),
        SystemPrompt = Localized(SystemPrompt, SystemPrompt, SystemPrompt, SystemPrompt),
        Shortcuts = new Dictionary<string, IReadOnlyDictionary<string, string>>(StringComparer.OrdinalIgnoreCase)
        {
            [WalletOpsHooshvareKeys.Shortcuts.ExplainWallet] = Localized("Explain the selected wallet balance and history", "موجودی و تاریخچه کیف انتخاب‌شده را توضیح بده", "اشرح رصيد المحفظة المحددة وتاريخها", "Explica el saldo y el historial del monedero seleccionado"),
            [WalletOpsHooshvareKeys.Shortcuts.ListWallets] = Localized("List wallets", "کیف‌ها را فهرست کن", "اعرض المحافظ", "Lista los monederos")
        }
    };

    private static IReadOnlyDictionary<string, string> Localized(string en, string fa, string ar, string es) =>
        new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase) { ["en"] = en, ["fa"] = fa, ["ar"] = ar, ["es"] = es };
}
