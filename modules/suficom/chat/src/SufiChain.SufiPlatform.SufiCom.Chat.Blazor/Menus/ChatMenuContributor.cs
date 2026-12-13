using Microsoft.Extensions.Localization;
using SufiChain.SufiPlatform.SufiCom.Chat.Features;
using SufiChain.SufiPlatform.SufiCom.Features;
using SufiChain.SufiPlatform.SufiCom.Chat.Localization;
using SufiChain.SufiPlatform.SufiCom.Chat.Permissions;
using SufiChain.SufiPlatform.UI.Navigation;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Blazor.Menus;

/// <summary>
/// Adds Chat portal inbox and admin navigation items.
/// </summary>
public class ChatMenuContributor : IMenuContributor
{
    public Task ConfigureMenuAsync(MenuConfigurationContext context)
    {
        if (context.Menu.Name == StandardMenus.Main)
        {
            ConfigureMainMenu(context);
        }

        return Task.CompletedTask;
    }

    private static void ConfigureMainMenu(MenuConfigurationContext context)
    {
        var l = context.GetLocalizer<ChatResource>();

        ConfigureChatInbox(context, l);
        ConfigureAdminMenu(context, l);
    }

    private static void ConfigureChatInbox(MenuConfigurationContext context, IStringLocalizer l)
    {
        var communications = GetOrCreateCommunicationsMenu(context, l);
        communications.AddItem(new ApplicationMenuItem(
            ChatMenus.Inbox,
            l["Menu:ChatInbox"],
            url: "/panel/portal/communications/chat/inbox",
            icon: "chat",
            order: 1
        ).RequirePermissions(ChatPermissions.Inbox.User)
        .RequireFeatures(ChatFeatures.Enable));
    }

    private static void ConfigureAdminMenu(MenuConfigurationContext context, IStringLocalizer l)
    {
        var communicationsMenu = GetOrCreateCommunicationsMenu(context, l);
        communicationsMenu.AddItem(new ApplicationMenuItem(
            ChatMenus.OperatorInbox,
            l["Menu:ChatOperatorInbox"],
            url: "/panel/communications/chat/operator",
            icon: "inbox",
            order: 2
        ).RequirePermissions(ChatPermissions.Inbox.Operator)
        .RequireFeatures(ChatFeatures.Enable, SufiComFeatures.Names.Channels));

        var setup = GetOrCreateSetupMenu(context, l);
        setup.AddItem(new ApplicationMenuItem(
            ChatMenus.Sessions,
            l["Menu:ChatSessions"],
            url: "/panel/admin/communications/chat/sessions",
            icon: "list",
            order: 5
        ).RequirePermissions(ChatPermissions.Sessions.Manage)
        .RequireFeatures(ChatFeatures.Enable));

        setup.AddItem(new ApplicationMenuItem(
            ChatMenus.Usage,
            l["Menu:ChatUsage"],
            url: "/panel/admin/communications/chat/usage",
            icon: "chart-line",
            order: 6
        ).RequirePermissions(ChatPermissions.Usage.View)
        .RequireFeatures(ChatFeatures.Enable));
    }

    private static ApplicationMenuItem GetOrCreateCommunicationsMenu(MenuConfigurationContext context, IStringLocalizer l)
    {
        var communicationsMenu = context.Menu.Items.FirstOrDefault(item => item.Name == "SufiCom");
        if (communicationsMenu != null)
        {
            communicationsMenu.IsCollapsed = false;
            return communicationsMenu;
        }

        communicationsMenu = new ApplicationMenuItem(
            "SufiCom",
            l["Menu:SufiCom"],
            icon: "sufi-com",
            order: 30)
        {
            IsCollapsed = false
        };
        context.Menu.AddItem(communicationsMenu);
        return communicationsMenu;
    }

    private static ApplicationMenuItem GetOrCreateSetupMenu(MenuConfigurationContext context, IStringLocalizer l)
    {
        var administration = context.Menu.GetAdministration();
        var setup = administration.Items.FirstOrDefault(item => item.Name == "SufiCom.Setup");
        if (setup != null)
        {
            return setup;
        }

        setup = new ApplicationMenuItem(
            "SufiCom.Setup",
            l["Menu:SufiCom"],
            icon: "sufi-com",
            order: 4)
        {
            IsCollapsed = false
        }.RequireFeatures(ChatFeatures.Enable);
        administration.AddItem(setup);
        return setup;
    }
}
