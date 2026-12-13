using SufiChain.SufiPlatform.SufiCom.Localization;
using SufiChain.SufiPlatform.SufiCom.Settings;
using Volo.Abp.Localization;
using Volo.Abp.Settings;

namespace SufiChain.SufiPlatform.SufiCom.Settings;

/// <summary>
/// Defines Communication Pro tenant settings.
/// </summary>
public class SufiComSettingDefinitionProvider : SettingDefinitionProvider
{
    public override void Define(ISettingDefinitionContext context)
    {
        context.Add(
            new SettingDefinition(
                SufiComSettings.LogRetentionDays,
                "90",
                displayName: L("Setting:SufiCom.LogRetentionDays"),
                description: L("Setting:SufiCom.LogRetentionDays.Description"),
                isVisibleToClients: false,
                isInherited: true),

            new SettingDefinition(
                SufiComSettings.DefaultTimeoutSeconds,
                "30",
                displayName: L("Setting:SufiCom.DefaultTimeoutSeconds"),
                description: L("Setting:SufiCom.DefaultTimeoutSeconds.Description"),
                isVisibleToClients: false,
                isInherited: true)
        );
    }

    private static LocalizableString L(string name)
    {
        return LocalizableString.Create<SufiComResource>(name);
    }
}
