using System.Threading.Tasks;
using Microsoft.Extensions.Localization;
using SufiChain.SufiPlatform.SufiCom.Features;
using SufiChain.SufiPlatform.SufiCom.Localization;
using SufiChain.SufiPlatform.SufiCom.Permissions;
using SufiChain.SufiPlatform.UI.Navigation;

namespace SufiChain.SufiPlatform.SufiCom.Blazor.Menus;

public class SufiComMenuContributor : IMenuContributor
{
    private const string CommunicationsGroupName = "SufiCom";

    public Task ConfigureMenuAsync(MenuConfigurationContext context)
    {
        if (context.Menu.Name == StandardMenus.Main)
        {
            return ConfigureMainMenuAsync(context);
        }

        return Task.CompletedTask;
    }

    private static Task ConfigureMainMenuAsync(MenuConfigurationContext context)
    {
        var l = context.GetLocalizer<SufiComResource>();
        var communicationsMenu = GetOrCreateCommunicationsMenu(context, l);
        var setup = GetOrCreateSetupMenu(context, l);

        setup.AddItem(new ApplicationMenuItem(
            "SufiCom.Channels",
            l["Menu:Channels"],
            url: "/panel/admin/communications/channels",
            icon: "layers",
            order: 1
        ).RequirePermissions(SufiComPermissions.Admin.Channels.Default)
         .RequireFeatures(SufiComFeatures.Names.Enable, SufiComFeatures.Names.Channels));

        setup.AddItem(BuildMessagingMenu(l));

        communicationsMenu.AddItem(new ApplicationMenuItem(
            "SufiCom.Notifications.Dashboard",
            l["Menu:NotificationDashboard"],
            url: "/panel/communications/providers/notifications/dashboard",
            icon: "activity",
            order: 3,
            requiredPermissionName: SufiComPermissions.Admin.Notifications.View)
            .RequireFeatures(SufiComFeatures.Names.Enable));

        communicationsMenu.AddItem(new ApplicationMenuItem(
            "SufiCom.Notifications.Compose",
            l["Menu:NotificationComposer"],
            url: "/panel/communications/providers/notifications/compose",
            icon: "send",
            order: 4,
            requiredPermissionName: SufiComPermissions.Admin.Notifications.Send)
            .RequireFeatures(SufiComFeatures.Names.Enable));

        AddCrmComposer(context, l);

        setup.AddItem(BuildProviderConfigurationMenu(l));

        context.Menu.GetPortal().AddItem(new ApplicationMenuItem(
            "SufiCom.Portal.Inbox",
            l["Menu:Inbox"],
            url: "/panel/portal/communications/inbox",
            icon: "bell",
            order: 15
        ).RequirePermissions(SufiComPermissions.Inbox.Default)
         .RequireFeatures(SufiComFeatures.Names.Enable, SufiComFeatures.Names.Inbox));

        return Task.CompletedTask;
    }

    private static ApplicationMenuItem BuildMessagingMenu(IStringLocalizer l)
    {
        var messagingGroup = new ApplicationMenuItem(
            "SufiCom.Communication",
            l["Menu:Communication"],
            icon: "send",
            order: 2
        ).RequirePermissions(SufiComPermissions.Admin.Default)
         .RequireFeatures(SufiComFeatures.Names.Enable);

        messagingGroup.AddItem(new ApplicationMenuItem(
            "SufiCom.Communication.MessageLogs",
            l["Menu:MessageLogs"],
            url: "/panel/admin/communications/providers/logs",
            icon: "list",
            requiredPermissionName: SufiComPermissions.Admin.Logs.View)
            .RequireFeatures(SufiComFeatures.Names.Enable, SufiComFeatures.Names.Logs));

        messagingGroup.AddItem(new ApplicationMenuItem(
            "SufiCom.Communication.Templates",
            l["Menu:Templates"],
            url: "/panel/admin/communications/providers/templates",
            icon: "file-text",
            requiredPermissionName: SufiComPermissions.Admin.Templates.Default)
            .RequireFeatures(SufiComFeatures.Names.Enable, SufiComFeatures.Names.Templates));

        return messagingGroup;
    }

    private static void AddCrmComposer(MenuConfigurationContext context, IStringLocalizer l)
    {
        var crm = context.Menu.Items.FirstOrDefault(item => item.Name == "SufiCRM");
        if (crm == null)
        {
            crm = new ApplicationMenuItem("SufiCRM", "SufiCRM", icon: "users", order: 41)
            {
                IsCollapsed = false
            };
            context.Menu.AddItem(crm);
        }

        if (crm.Items.Any(item => item.Name == "SufiCRM.NotificationComposer"))
        {
            return;
        }

        crm.AddItem(new ApplicationMenuItem(
            "SufiCRM.NotificationComposer",
            l["Menu:NotificationComposer"],
            url: "/panel/crm/notifications/compose",
            icon: "send",
            order: 6
        ).RequirePermissions(SufiComPermissions.Admin.Notifications.Send)
         .RequireFeatures(SufiComFeatures.Names.Enable));
    }

    private static ApplicationMenuItem BuildProviderConfigurationMenu(IStringLocalizer l)
    {
        var providerConfigGroup = new ApplicationMenuItem(
            "SufiCom.ProviderConfiguration",
            l["Menu:ProviderConfiguration"],
            icon: "settings",
            order: 4
        ).RequirePermissions(SufiComPermissions.Admin.Configuration.Manage)
         .RequireFeatures(SufiComFeatures.Names.Enable);

        providerConfigGroup.AddItem(new ApplicationMenuItem(
            "SufiCom.ProviderConfiguration.TelegramConnections",
            l["Menu:TelegramConnections"],
            url: "/panel/admin/communications/telegram/connections",
            icon: "message-circle",
            requiredPermissionName: SufiComPermissions.Admin.TelegramConnections.View)
            .RequireFeatures(SufiComFeatures.Names.Enable, SufiComFeatures.Names.TelegramChannel));

        return providerConfigGroup;
    }

    private static ApplicationMenuItem GetOrCreateCommunicationsMenu(
        MenuConfigurationContext context,
        IStringLocalizer l)
    {
        var communicationsMenu = context.Menu.Items.FirstOrDefault(i => i.Name == CommunicationsGroupName);
        if (communicationsMenu != null)
        {
            communicationsMenu.IsCollapsed = false;
            communicationsMenu.RequireFeatures(SufiComFeatures.Names.Enable);
            return communicationsMenu;
        }

        communicationsMenu = new ApplicationMenuItem(
            CommunicationsGroupName,
            l["Menu:SufiCom"],
            icon: "sufi-com",
            order: 30
        ).RequireFeatures(SufiComFeatures.Names.Enable);
        communicationsMenu.IsCollapsed = false;
        context.Menu.AddItem(communicationsMenu);

        return communicationsMenu;
    }

    private static ApplicationMenuItem GetOrCreateSetupMenu(
        MenuConfigurationContext context,
        IStringLocalizer l)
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
        }.RequireFeatures(SufiComFeatures.Names.Enable);
        administration.AddItem(setup);
        return setup;
    }
}
