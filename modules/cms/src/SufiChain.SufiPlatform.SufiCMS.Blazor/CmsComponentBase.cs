using System.Globalization;
using Microsoft.AspNetCore.Components;
using SufiChain.SufiPlatform.SufiCMS.Localization;
using SufiChain.SufiPlatform.UI.Blazor;
using SufiChain.SufiPlatform.UI.Blazor.Timing;

namespace SufiChain.SufiPlatform.SufiCMS.Blazor;

public abstract class CMSComponentBase : SufiComponentBase
{
    private TimeZoneInfo _displayZone = UserTimeZoneDisplay.DefaultZone;
    private bool _displayZoneLoaded;

    protected CMSComponentBase()
    {
        LocalizationResource = typeof(SufiCMSResource);
    }

    protected string FormatZoned(DateTime? value, string format = "g")
    {
        if (value == null)
        {
            return string.Empty;
        }

        return UserTimeZoneDisplay.FormatWithZone(value.Value, format, _displayZone, CultureInfo.CurrentCulture);
    }

    public override async Task SetParametersAsync(ParameterView parameters)
    {
        await base.SetParametersAsync(parameters);
        if (_displayZoneLoaded)
        {
            return;
        }

        _displayZoneLoaded = true;
        try
        {
            _displayZone = await UserTimeZoneDisplay.LoadAsync(ScopedServices);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
        }
    }
}
