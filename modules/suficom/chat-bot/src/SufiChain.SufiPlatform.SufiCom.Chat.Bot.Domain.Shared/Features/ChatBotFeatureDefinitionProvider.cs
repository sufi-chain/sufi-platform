using SufiChain.SufiPlatform.SufiCom.Chat.Bot.Localization;
using Volo.Abp.Features;
using Volo.Abp.Localization;
using Volo.Abp.Validation.StringValues;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Bot.Features;

public class ChatBotFeatureDefinitionProvider : FeatureDefinitionProvider
{
    public override void Define(IFeatureDefinitionContext context)
    {
        var group = context.AddGroup(ChatBotFeatures.GroupName, L("Menu:ChatBot"));

        group.AddFeature(
            ChatBotFeatures.Enable,
            defaultValue: "false",
            displayName: L("Feature:ChatBot.Enable"),
            description: L("Feature:ChatBot.Enable.Description"),
            valueType: new ToggleStringValueType());

        group.AddFeature(
            ChatBotFeatures.AiReplies,
            defaultValue: "false",
            displayName: L("Feature:ChatBot.AiReplies"),
            description: L("Feature:ChatBot.AiReplies.Description"),
            valueType: new ToggleStringValueType());
    }

    private static LocalizableString L(string name)
    {
        return LocalizableString.Create<ChatBotResource>(name);
    }
}
