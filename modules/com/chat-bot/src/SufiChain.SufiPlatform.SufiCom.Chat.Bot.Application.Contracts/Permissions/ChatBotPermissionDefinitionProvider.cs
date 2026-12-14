using SufiChain.SufiPlatform.SufiCom.Chat.Bot.Localization;
using Volo.Abp.Authorization.Permissions;
using Volo.Abp.Localization;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Bot.Permissions;

public class ChatBotPermissionDefinitionProvider : PermissionDefinitionProvider
{
    public override void Define(IPermissionDefinitionContext context)
    {
        var group = context.AddGroup(ChatBotPermissions.GroupName, L("Permission:ChatBot"));

        var bots = group.AddPermission(ChatBotPermissions.Bots.Default, L("Permission:Bots"));
        bots.AddChild(ChatBotPermissions.Bots.Manage, L("Permission:Manage"));

        var sessions = group.AddPermission(ChatBotPermissions.Sessions.View, L("Permission:Sessions"));
        sessions.AddChild(ChatBotPermissions.Sessions.Handoff, L("Permission:Handoff"));

        group.AddPermission(ChatBotPermissions.Bindings.Manage, L("Permission:Bindings"));
    }

    private static LocalizableString L(string name)
    {
        return LocalizableString.Create<ChatBotResource>(name);
    }
}
