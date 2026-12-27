using SufiChain.SufiPlatform.SufiWorks.LiveChat.Localization;
using SufiChain.SufiPlatform.SufiWorks.LiveChat.Permissions;
using SufiChain.SufiPlatform.SufiWorks.Features;
using SufiChain.SufiPlatform.UI.Navigation;

namespace SufiChain.SufiPlatform.SufiWorks.LiveChat.Blazor.Menus;

public class LiveChatMenuContributor : IMenuContributor
{
    public Task ConfigureMenuAsync(MenuConfigurationContext context)
    {
        if (context.Menu.Name != StandardMenus.Main)
        {
            return Task.CompletedTask;
        }

        var l = context.GetLocalizer<LiveChatResource>();

        // Reuse the shared HelpDesk parent menu (created by the KnowledgeBase/Ticketing
        // contributor), or create it here when those modules are not loaded.
        var helpDeskMenu = context.Menu.Items.FirstOrDefault(x => x.Name == LiveChatMenus.HelpDesk)
            ?? new ApplicationMenuItem(
                LiveChatMenus.HelpDesk,
                l["Menu:HelpDesk"],
                icon: "life-buoy",
                order: 42
            )
            {
                IsCollapsed = false
            };

        helpDeskMenu.IsCollapsed = false;

        if (!context.Menu.Items.Contains(helpDeskMenu))
        {
            context.Menu.AddItem(helpDeskMenu);
        }

        helpDeskMenu.AddItem(new ApplicationMenuItem(
            LiveChatMenus.OperatorConsole,
            l["Menu:LiveChatOperatorConsole"],
            url: LiveChatMenus.OperatorConsoleUrl,
            icon: "message-circle",
            order: 3
        ).RequirePermissions(LiveChatPermissions.Sessions.View)
        .RequireFeatures(HelpDeskFeatures.Names.LiveChat));

        return Task.CompletedTask;
    }
}
