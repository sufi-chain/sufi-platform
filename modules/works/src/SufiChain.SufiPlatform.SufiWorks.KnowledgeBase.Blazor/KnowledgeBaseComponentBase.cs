using SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Localization;
using SufiChain.SufiPlatform.UI.Blazor;

namespace SufiChain.SufiPlatform.SufiWorks.KnowledgeBase;

public abstract class KnowledgeBaseComponentBase : SufiComponentBase
{
    protected KnowledgeBaseComponentBase()
    {
        LocalizationResource = typeof(KnowledgeBaseResource);
    }
}
