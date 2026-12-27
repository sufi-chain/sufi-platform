using SufiChain.SufiPlatform.SufiWorks.Localization;
using SufiChain.SufiPlatform.UI.Blazor;

namespace SufiChain.SufiPlatform.SufiWorks;

public abstract class HelpDeskComponentBase : SufiComponentBase
{
    protected HelpDeskComponentBase()
    {
        LocalizationResource = typeof(HelpDeskResource);
    }
}
