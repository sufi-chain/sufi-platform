using SufiChain.SufiPlatform.SufiForms.Localization;
using SufiChain.SufiPlatform.UI.Blazor;

namespace SufiChain.SufiPlatform.SufiForms.Blazor;

/// <summary>
/// Base class for all SufiForms Blazor components.
/// Sets the localization resource to <see cref="SufiFormsResource"/>.
/// </summary>
public abstract class SufiFormsComponentBase : SufiComponentBase
{
    protected SufiFormsComponentBase()
    {
        LocalizationResource = typeof(SufiFormsResource);
    }
}
