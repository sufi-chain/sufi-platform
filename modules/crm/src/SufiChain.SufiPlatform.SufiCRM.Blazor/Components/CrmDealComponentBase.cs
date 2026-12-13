using Microsoft.AspNetCore.Components;
using SufiChain.SufiPlatform.SufiCRM.Localization;
using SufiChain.SufiPlatform.UI.Blazor;
using SufiChain.SufiPlatform.UI.Blazor.Timing;

namespace SufiChain.SufiPlatform.SufiCRM.Components;

public abstract class CrmDealComponentBase : SufiComponentBase
{
    private TimeZoneInfo _displayZone = UserTimeZoneDisplay.DefaultZone;
    private bool _displayZoneLoaded;

    protected CrmDealComponentBase()
    {
        LocalizationResource = typeof(CrmResource);
    }

    protected string FormatDisplayTime(DateTime value, string format = "g") =>
        UserTimeZoneDisplay.Format(value, format, _displayZone);

    public override async Task SetParametersAsync(ParameterView parameters)
    {
        await base.SetParametersAsync(parameters);
        await EnsureDisplayZoneAsync();
    }

    private async Task EnsureDisplayZoneAsync()
    {
        if (_displayZoneLoaded)
        {
            return;
        }

        _displayZoneLoaded = true;
        try
        {
            _displayZone = await UserTimeZoneDisplay.LoadAsync(ScopedServices);
        }
        catch (Exception exception) when (IsIgnorableLifetimeException(exception) || exception is InvalidOperationException)
        {
        }
    }
}
