using SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.Localization;
using SufiChain.SufiPlatform.UI.Blazor;

namespace SufiChain.SufiPlatform.HelpDesk.KnowledgeBase;

public abstract class KnowledgeBaseComponentBase : SufiComponentBase
{
    protected KnowledgeBaseComponentBase()
    {
        LocalizationResource = typeof(KnowledgeBaseResource);
    }
}
