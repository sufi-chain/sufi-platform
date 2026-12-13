using SufiChain.SufiPlatform.Localization;
using SufiChain.SufiPlatform.SufiFinance.Localization;
using SufiChain.SufiPlatform.UI.Blazor;

namespace SufiChain.SufiPlatform.SufiFinance.Wallets.Blazor;

public abstract class SufiFinanceWalletsComponentBase : SufiComponentBase
{
    protected SufiFinanceWalletsComponentBase()
    {
        LocalizationResource = typeof(SufiFinanceResource);
    }

    /// <summary>Two decimals, culture grouping, Persian digits under fa (sufi-chain#193 G-326).</summary>
    protected static string FormatAmount(decimal amount) => SufiMoneyFormat.Format(amount);
}
