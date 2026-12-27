using Microsoft.AspNetCore.Components;
using SufiChain.SufiPlatform.SufiWorks.LiveChat.Localization;
using SufiChain.SufiPlatform.UI.Blazor;
using SufiChain.SufiPlatform.UI.Blazor.Timing;

namespace SufiChain.SufiPlatform.SufiWorks.LiveChat.Blazor;

public abstract class LiveChatComponentBase : SufiComponentBase
{
    private TimeZoneInfo _displayZone = UserTimeZoneDisplay.DefaultZone;
    private bool _displayZoneLoaded;

    protected LiveChatComponentBase()
    {
        LocalizationResource = typeof(LiveChatResource);
    }

    protected string FormatDisplayTime(DateTime value, string format = "g") =>
        UserTimeZoneDisplay.Format(value, format, _displayZone);

    protected void UseDisplayZone(TimeZoneInfo zone)
    {
        _displayZone = zone;
        _displayZoneLoaded = true;
    }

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
