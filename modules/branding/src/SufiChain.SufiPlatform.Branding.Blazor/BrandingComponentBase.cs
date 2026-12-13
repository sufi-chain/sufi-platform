using SufiChain.SufiPlatform.Settings.Blazor;
using SufiChain.SufiPlatform.Branding.Localization;

namespace SufiChain.SufiPlatform.Branding.Blazor;

/// <summary>
/// Base class for Branding Blazor components. Uses the Branding localization
/// resource (which inherits the framework resource) so module-specific keys resolve.
/// </summary>
public abstract class BrandingComponentBase : SettingsComponentBase
{
    protected BrandingComponentBase()
    {
        LocalizationResource = typeof(SufiBrandingResource);
    }
}
