using System.Globalization;
using Microsoft.Extensions.Options;
using SufiChain.SufiPlatform.Settings;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Localization;

namespace SufiChain.SufiPlatform.SufiCom.Notifications;

public class RecipientNotificationCultureResolver : ITransientDependency
{
    protected ISettingManager SettingManager { get; }
    protected AbpLocalizationOptions LocalizationOptions { get; }

    public RecipientNotificationCultureResolver(
        ISettingManager settingManager,
        IOptions<AbpLocalizationOptions> localizationOptions)
    {
        SettingManager = settingManager;
        LocalizationOptions = localizationOptions.Value;
    }

    public virtual async Task<string> ResolveAsync(Guid userId, string? explicitCulture = null)
    {
        if (TryNormalize(explicitCulture, out var culture))
        {
            return culture;
        }

        var userCulture = await SettingManager.GetOrNullForUserAsync(
            userId,
            SufiLocalizationSettingNames.DefaultLanguage,
            fallback: false);
        if (TryNormalize(userCulture, out culture))
        {
            return culture;
        }

        var globalCulture = await SettingManager.GetOrNullAsync(
            SufiLocalizationSettingNames.DefaultLanguage,
            tenantId: null,
            fallback: false);
        if (TryNormalize(globalCulture, out culture))
        {
            return culture;
        }

        foreach (var language in LocalizationOptions.Languages)
        {
            if (TryNormalize(language.UiCultureName, out culture) ||
                TryNormalize(language.CultureName, out culture))
            {
                return culture;
            }
        }

        return "fa";
    }

    protected virtual bool TryNormalize(string? cultureName, out string culture)
    {
        culture = string.Empty;
        if (string.IsNullOrWhiteSpace(cultureName))
        {
            return false;
        }

        try
        {
            culture = CultureInfo.GetCultureInfo(cultureName.Trim()).Name;
            return !string.IsNullOrWhiteSpace(culture);
        }
        catch (CultureNotFoundException)
        {
            return false;
        }
    }
}
