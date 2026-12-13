using SufiChain.SufiPlatform.HelpDesk.Localization;
using SufiChain.SufiPlatform.HelpDesk.Permissions;
using SufiChain.SufiPlatform.UI.Navigation;

namespace SufiChain.SufiPlatform.HelpDesk.Blazor.Menus;

public class HelpDeskMenuContributor : IMenuContributor
{
    public Task ConfigureMenuAsync(MenuConfigurationContext context)
    {
        if (context.Menu.Name != StandardMenus.Main)
        {
            return Task.CompletedTask;
        }

        var l = context.GetLocalizer<HelpDeskResource>();
        var administration = context.Menu.GetAdministration();
        var setup = administration.Items.FirstOrDefault(item => item.Name == "SufiHelpDesk.Setup")
            ?? new ApplicationMenuItem("SufiHelpDesk.Setup", l["Menu:HelpDesk"], icon: "life-buoy", order: 7)
            {
                IsCollapsed = false
            };
        if (!administration.Items.Contains(setup))
        {
            administration.AddItem(setup);
        }

        setup.AddItem(new ApplicationMenuItem(
            HelpDeskMenus.Projects,
            l["Menu:HelpDeskProjects"],
            url: "/panel/admin/helpdesk/projects",
            icon: "settings",
            order: 1
        ).RequirePermissions(HelpDeskPermissions.Projects.Default));

        var helpDeskMenu = context.Menu.Items.FirstOrDefault(item => item.Name == HelpDeskMenus.GroupName)
            ?? new ApplicationMenuItem(
                HelpDeskMenus.GroupName,
                l["Menu:HelpDesk"],
                icon: "life-buoy",
                order: 42)
            {
                IsCollapsed = false
            };
        helpDeskMenu.IsCollapsed = false;
        if (!context.Menu.Items.Contains(helpDeskMenu))
        {
            context.Menu.AddItem(helpDeskMenu);
        }

        helpDeskMenu.AddItem(new ApplicationMenuItem(
            HelpDeskMenus.Budgets,
            l["Menu:HelpDeskBudgets"],
            url: "/panel/helpdesk/budgets",
            icon: "chart-pie",
            order: 6
        ).RequirePermissions(HelpDeskPermissions.Budgets.Default));

        return Task.CompletedTask;
    }
}
