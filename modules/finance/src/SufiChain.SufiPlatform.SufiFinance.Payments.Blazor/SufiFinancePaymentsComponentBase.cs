using SufiChain.SufiPlatform.SufiFinance.Localization;
using SufiChain.SufiPlatform.UI.Blazor;

namespace SufiChain.SufiPlatform.SufiFinance.Payments.Blazor;

public abstract class SufiFinancePaymentsComponentBase : SufiComponentBase
{
    protected SufiFinancePaymentsComponentBase()
    {
        LocalizationResource = typeof(SufiFinanceResource);
    }
}
