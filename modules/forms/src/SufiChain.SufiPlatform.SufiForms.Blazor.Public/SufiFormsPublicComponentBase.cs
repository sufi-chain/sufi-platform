using SufiChain.SufiPlatform.SufiForms.Localization;
using SufiChain.SufiPlatform.UI.Blazor;

namespace SufiChain.SufiPlatform.SufiForms.Blazor.Public;

/// <summary>
/// Base class for SufiForms public/embeddable Blazor components.
/// </summary>
public abstract class SufiFormsPublicComponentBase : SufiComponentBase
{
    protected SufiFormsPublicComponentBase()
    {
        LocalizationResource = typeof(SufiFormsResource);
    }
}
