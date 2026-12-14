using Volo.Abp.Settings;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Settings;

public class ChatGeneralSettingDefinitionProvider : SettingDefinitionProvider
{
    public override void Define(ISettingDefinitionContext context)
    {
        context.Add(
            new SettingDefinition(
                ChatSettingNames.General.EnableFileAttachments,
                true.ToString().ToLowerInvariant(),
                isVisibleToClients: true,
                isInherited: true),
            new SettingDefinition(
                ChatSettingNames.General.EmptyAssistantSessionMinutes,
                "60",
                isVisibleToClients: false,
                isInherited: true));
    }
}
