using SufiChain.SufiPlatform.SufiCom.Chat.Bot.Features;
using SufiChain.SufiPlatform.SufiCom.Chat.Bot.Localization;
using SufiChain.SufiPlatform.SufiCom.Chat.Bot.Permissions;
using SufiChain.SufiPlatform.UI.Navigation;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Bot.Blazor.Menus;

public class ChatBotMenuContributor : IMenuContributor
{
    public Task ConfigureMenuAsync(MenuConfigurationContext context)
    {
        if (context.Menu.Name != StandardMenus.Main)
        {
            return Task.CompletedTask;
        }

        var l = context.GetLocalizer<ChatBotResource>();
        var administration = context.Menu.GetAdministration();
        var setup = administration.Items.FirstOrDefault(item => item.Name == "SufiCom.Setup");
        if (setup == null)
        {
            setup = new ApplicationMenuItem(
                "SufiCom.Setup",
                l["Menu:SufiCom"],
                icon: "sufi-com",
                order: 4)
            {
                IsCollapsed = false
            };
            administration.AddItem(setup);
        }

        setup.AddItem(new ApplicationMenuItem(
            ChatBotMenus.Bots,
            l["Menu:ChatBot"],
            url: "/panel/admin/communications/chat-bot/bots",
            icon: "bot",
            order: 7
        ).RequirePermissions(ChatBotPermissions.Bots.Default)
        .RequireFeatures(ChatBotFeatures.Enable));
        return Task.CompletedTask;
    }
}
