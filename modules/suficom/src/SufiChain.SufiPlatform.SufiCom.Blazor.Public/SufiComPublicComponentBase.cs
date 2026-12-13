using Microsoft.AspNetCore.Components;
using SufiChain.SufiPlatform.SufiCom.Localization;
using SufiChain.SufiPlatform.SufiCom.Templates;
using SufiChain.SufiPlatform.UI.Blazor;
using SufiChain.SufiPlatform.UI.Blazor.Timing;
using Volo.Abp.Timing;

namespace SufiChain.SufiPlatform.SufiCom.Blazor.Public;

/// <summary>
/// Base class for shared Communications Blazor components reused across modules.
/// </summary>
public abstract class SufiComPublicComponentBase : SufiComponentBase
{
    private IClock? _clock;
    private TimeZoneInfo _displayZone = UserTimeZoneDisplay.DefaultZone;
    private bool _displayZoneLoaded;

    /// <summary>
    /// ABP clock used when converting persisted UTC timestamps for display.
    /// </summary>
    protected IClock Clock => LazyGetRequiredService(ref _clock);

    protected SufiComPublicComponentBase()
    {
        LocalizationResource = typeof(SufiComResource);
    }

    protected string ResolveTemplateDisplayName(string templateKey) =>
        MessageTemplateLocalizationHelper.ResolveDisplayName(L, templateKey);

    protected string? ResolveTemplateDescription(string templateKey, string? fallbackDescription = null) =>
        MessageTemplateLocalizationHelper.ResolveDescription(L, templateKey, fallbackDescription);

    /// <summary>
    /// Formats a persisted <see cref="DateTime"/> for UI display.
    /// Do not call <see cref="DateTime.ToLocalTime"/> on Clock values when
    /// <c>AbpClockOptions.Kind</c> is Unspecified/Local — those values are already
    /// server wall-clock, and ToLocalTime would treat Unspecified as UTC and add
    /// the Tehran (+03:30) offset again.
    /// </summary>
    protected virtual string FormatDateTime(DateTime dateTime, string format = "g")
    {
        return GetDisplayDateTime(dateTime).ToString(format);
    }

    /// <summary>
    /// Converts a persisted timestamp to the value that should be shown in the UI.
    /// </summary>
    protected virtual DateTime GetDisplayDateTime(DateTime dateTime)
    {
        return UserTimeZoneDisplay.ToDisplayTime(dateTime, _displayZone);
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
