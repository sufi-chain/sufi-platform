using SufiChain.SufiPlatform.SufiCom.Channels;
using Volo.Abp;
using Volo.Abp.Settings;

namespace SufiChain.SufiPlatform.SufiCom.Configuration;

public static class ChannelProviderSettingsHelper
{
    public static async Task<bool> IsEnabledAsync(ISettingProvider settingProvider, string enabledSettingName)
    {
        var value = await settingProvider.GetOrNullAsync(enabledSettingName);
        return bool.TryParse(value, out var parsed) && parsed;
    }

    public static async Task<Dictionary<string, string>> ReadProviderSettingsAsync(
        ISettingProvider settingProvider,
        Func<string, string> settingNameResolver,
        IReadOnlyList<ProviderSettingField> fields)
    {
        var settings = new Dictionary<string, string>();

        foreach (var field in fields)
        {
            var value = await settingProvider.GetOrNullAsync(settingNameResolver(field.Key));
            if (value.IsNullOrWhiteSpace())
            {
                continue;
            }

            settings[field.Key] = value;
        }

        return settings;
    }

    public static bool IsComplete(IReadOnlyList<ProviderSettingField> fields, Dictionary<string, string> settings)
    {
        return fields
            .Where(field => field.IsRequired)
            .All(field => settings.TryGetValue(field.Key, out var value) && !value.IsNullOrWhiteSpace());
    }
}
