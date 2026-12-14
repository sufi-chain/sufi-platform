using SufiChain.SufiPlatform.SufiCom.Channels;
using Volo.Abp.Settings;

namespace SufiChain.SufiPlatform.SufiCom.Settings;

public class SmsChannelSettingDefinitionProvider : SettingDefinitionProvider
{
    public override void Define(ISettingDefinitionContext context)
    {
        context.Add(
            new SettingDefinition(SufiComSettingNames.SmsChannel.Enabled, "false", isVisibleToClients: false, isInherited: true),
            new SettingDefinition(SufiComSettingNames.SmsChannel.ProviderCode, string.Empty, isVisibleToClients: false, isInherited: true),
            new SettingDefinition(SufiComSettingNames.SmsChannel.Setting("ApiKey"), string.Empty, isVisibleToClients: false, isInherited: true, isEncrypted: true),
            new SettingDefinition(SufiComSettingNames.SmsChannel.Setting("SenderNumber"), string.Empty, isVisibleToClients: false, isInherited: true),
            new SettingDefinition(SufiComSettingNames.SmsChannel.Setting("BaseUrl"), string.Empty, isVisibleToClients: false, isInherited: true),
            new SettingDefinition(SufiComSettingNames.SmsChannel.Setting("TimeoutSeconds"), "30", isVisibleToClients: false, isInherited: true),
            new SettingDefinition(SufiComSettingNames.SmsChannel.Setting(OtpProviderSettingKeys.Template), string.Empty, isVisibleToClients: false, isInherited: true),
            new SettingDefinition(SufiComSettingNames.SmsChannel.Setting(OtpProviderSettingKeys.CodeParameterName), string.Empty, isVisibleToClients: false, isInherited: true),
            new SettingDefinition(SufiComSettingNames.SmsChannel.Setting(OtpProviderSettingKeys.SenderNumber), string.Empty, isVisibleToClients: false, isInherited: true));

        foreach (var key in OtpProviderSettingKeys.PurposeTemplateKeys)
        {
            context.Add(new SettingDefinition(SufiComSettingNames.SmsChannel.Setting(key), string.Empty, isVisibleToClients: false, isInherited: true));
        }
    }
}
