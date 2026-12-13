using SufiChain.SufiPlatform.SufiCMS;
using SufiChain.SufiPlatform.SufiCMS.Localization;
using Volo.Abp.Localization;
using Volo.Abp.Settings;

namespace SufiChain.SufiPlatform.SufiCMS.Settings;

public class CMSSettingDefinitionProvider : SettingDefinitionProvider
{
    public override void Define(ISettingDefinitionContext context)
    {
        context.Add(
            new SettingDefinition(
                CMSSettings.HooshvareSiteBuilder,
                defaultValue: SufiCMSHooshvareKeys.SiteBuilder,
                displayName: L("Setting:" + CMSSettings.HooshvareSiteBuilder),
                isVisibleToClients: false,
                isInherited: true),
            new SettingDefinition(
                CMSSettings.HooshvareWriter,
                defaultValue: SufiCMSHooshvareKeys.Writer,
                displayName: L("Setting:" + CMSSettings.HooshvareWriter),
                isVisibleToClients: false,
                isInherited: true),
            new SettingDefinition(
                CMSSettings.HooshvareSiteOps,
                defaultValue: SufiCMSHooshvareKeys.SiteOps,
                displayName: L("Setting:" + CMSSettings.HooshvareSiteOps),
                isVisibleToClients: false,
                isInherited: true),
            new SettingDefinition(
                CMSSettings.EngagementEnabled,
                defaultValue: "false",
                displayName: L("Setting:" + CMSSettings.EngagementEnabled),
                isVisibleToClients: false,
                isInherited: true),
            PublicHost()
        );
    }

    private static SettingDefinition PublicHost()
    {
        var setting = new SettingDefinition(
            CMSSettings.PublicHostTenantSites,
            defaultValue: "false",
            displayName: L("Setting:" + CMSSettings.PublicHostTenantSites),
            isVisibleToClients: false,
            isInherited: true);
        setting.Providers.Add(DefaultValueSettingValueProvider.ProviderName);
        setting.Providers.Add(ConfigurationSettingValueProvider.ProviderName);
        setting.Providers.Add(GlobalSettingValueProvider.ProviderName);
        return setting;
    }

    private static LocalizableString L(string name)
    {
        return LocalizableString.Create<SufiCMSResource>(name);
    }
}
