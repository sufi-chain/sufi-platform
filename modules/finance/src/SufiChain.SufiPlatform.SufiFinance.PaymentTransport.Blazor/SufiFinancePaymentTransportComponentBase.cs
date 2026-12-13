using SufiChain.SufiPlatform.SufiFinance.Localization;
using SufiChain.SufiPlatform.UI.Blazor;

namespace SufiChain.SufiPlatform.SufiFinance.PaymentTransport;

public abstract class SufiFinancePaymentTransportComponentBase : SufiComponentBase
{
    protected SufiFinancePaymentTransportComponentBase()
    {
        LocalizationResource = typeof(SufiFinanceResource);
    }
}
