using SufiChain.SufiPlatform.SufiFinance.Localization;
using SufiChain.SufiPlatform.UI.Blazor;
namespace SufiChain.SufiPlatform.SufiFinance.Blazor;
public abstract class SufiFinanceComponentBase : SufiComponentBase
{
 protected SufiFinanceComponentBase() => LocalizationResource = typeof(SufiFinanceResource);
}
