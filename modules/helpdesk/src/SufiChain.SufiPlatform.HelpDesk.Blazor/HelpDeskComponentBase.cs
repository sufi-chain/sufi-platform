using SufiChain.SufiPlatform.HelpDesk.Localization;
using SufiChain.SufiPlatform.UI.Blazor;

namespace SufiChain.SufiPlatform.HelpDesk;

public abstract class HelpDeskComponentBase : SufiComponentBase
{
    protected HelpDeskComponentBase()
    {
        LocalizationResource = typeof(HelpDeskResource);
    }
}
