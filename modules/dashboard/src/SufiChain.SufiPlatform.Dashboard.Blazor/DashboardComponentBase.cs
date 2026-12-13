using SufiChain.SufiPlatform.Dashboard.Localization;
using SufiChain.SufiPlatform.UI.Blazor;

namespace SufiChain.SufiPlatform.Dashboard.Blazor;

/// <summary>
/// Base class for Dashboard Blazor components. Uses the Dashboard localization
/// resource and inherits SufiComponentBase (L, loading state, auth, messages).
/// </summary>
public abstract class DashboardComponentBase : SufiComponentBase
{
    protected DashboardComponentBase()
    {
        LocalizationResource = typeof(SufiDashboardResource);
    }
}
