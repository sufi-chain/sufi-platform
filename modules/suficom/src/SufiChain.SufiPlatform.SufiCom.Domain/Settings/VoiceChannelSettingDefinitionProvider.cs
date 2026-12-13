using SufiChain.SufiPlatform.SufiCom.Channels;
using Volo.Abp.Settings;

namespace SufiChain.SufiPlatform.SufiCom.Settings;

public class VoiceChannelSettingDefinitionProvider : SettingDefinitionProvider
{
    public override void Define(ISettingDefinitionContext context)
    {
        context.Add(
            new SettingDefinition(SufiComSettingNames.VoiceChannel.Enabled, "false", isVisibleToClients: false, isInherited: true),
            new SettingDefinition(SufiComSettingNames.VoiceChannel.ProviderCode, string.Empty, isVisibleToClients: false, isInherited: true),
            new SettingDefinition(SufiComSettingNames.VoiceChannel.Setting("ApiKey"), string.Empty, isVisibleToClients: false, isInherited: true, isEncrypted: true),
            new SettingDefinition(SufiComSettingNames.VoiceChannel.Setting(OtpProviderSettingKeys.Template), string.Empty, isVisibleToClients: false, isInherited: true));

        foreach (var key in OtpProviderSettingKeys.PurposeTemplateKeys)
        {
            context.Add(new SettingDefinition(SufiComSettingNames.VoiceChannel.Setting(key), string.Empty, isVisibleToClients: false, isInherited: true));
        }
    }
}
