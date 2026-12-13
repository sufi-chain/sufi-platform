using SufiChain.SufiPlatform.SufiFinance.Localization;
using SufiChain.SufiPlatform.UI.Blazor;

namespace SufiChain.SufiPlatform.SufiFinance.ExchangeRates.Blazor;

public abstract class SufiFinanceExchangeRatesComponentBase : SufiComponentBase
{
    protected SufiFinanceExchangeRatesComponentBase()
    {
        LocalizationResource = typeof(SufiFinanceResource);
    }
}
