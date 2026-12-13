using SufiChain.SufiPlatform.SufiAI.Hooshvare;
using SufiChain.SufiPlatform.UI.Blazor;

namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Blazor.Public;

public abstract class AIHooshvarePublicComponentBase : SufiComponentBase
{
    protected AIHooshvarePublicComponentBase()
    {
        LocalizationResource = typeof(AIHooshvareResource);
    }
}
