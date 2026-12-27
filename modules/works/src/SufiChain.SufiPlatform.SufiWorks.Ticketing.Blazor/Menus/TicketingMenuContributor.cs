using SufiChain.SufiPlatform.SufiWorks.Ticketing.Localization;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Permissions;
using SufiChain.SufiPlatform.SufiWorks.Features;
using SufiChain.SufiPlatform.UI.Navigation;

namespace SufiChain.SufiPlatform.SufiWorks.Ticketing.Blazor.Menus;

public class TicketingMenuContributor : IMenuContributor
{
    public Task ConfigureMenuAsync(MenuConfigurationContext context)
    {
        if (context.Menu.Name != StandardMenus.Main)
        {
            return Task.CompletedTask;
        }

        var l = context.GetLocalizer<TicketingResource>();

        context.Menu.GetPortal().AddItem(new ApplicationMenuItem(
            TicketingMenus.PortalMyTickets,
            l["Menu:MyTickets"],
            url: TicketingMenus.PortalMyTicketsUrl,
            icon: "life-buoy",
            order: 30
        ).RequirePermissions(TicketingPermissions.Tickets.My)
        .RequireFeatures(HelpDeskFeatures.Names.Ticketing));

        var helpDeskMenu = context.Menu.Items.FirstOrDefault(x => x.Name == TicketingMenus.HelpDesk)
            ?? new ApplicationMenuItem(
                TicketingMenus.HelpDesk,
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
            TicketingMenus.DailyWork,
            l["Menu:DailyWork"],
            url: TicketingMenus.WorkUrl,
            icon: "activity",
            order: 2
        ).RequirePermissions(TicketingPermissions.Tickets.Default)
        .RequireFeatures(HelpDeskFeatures.Names.Ticketing));

        return Task.CompletedTask;
    }
}
