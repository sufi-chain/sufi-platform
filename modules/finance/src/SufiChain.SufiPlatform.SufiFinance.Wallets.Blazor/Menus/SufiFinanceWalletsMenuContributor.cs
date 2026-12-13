using SufiChain.SufiPlatform.SufiFinance.Localization;
using SufiChain.SufiPlatform.SufiFinance.Wallets.Permissions;
using SufiChain.SufiPlatform.SufiFinance.Blazor.Menus;
using SufiChain.SufiPlatform.UI.Navigation;

namespace SufiChain.SufiPlatform.SufiFinance.Wallets.Blazor.Menus;

public class SufiFinanceWalletsMenuContributor : IMenuContributor
{
    public Task ConfigureMenuAsync(MenuConfigurationContext context)
    {
        if (context.Menu.Name != StandardMenus.Main)
        {
            return Task.CompletedTask;
        }

        var localizer = context.GetLocalizer<SufiFinanceResource>();
        var finance = context.Menu.Items.FirstOrDefault(item => item.Name == SufiFinanceMenus.GroupName)
            ?? new ApplicationMenuItem("SufiFinance", localizer["Menu:SufiFinance"], icon: "wallet", order: 60);

        if (!context.Menu.Items.Contains(finance))
        {
            context.Menu.AddItem(finance);
        }

        finance.RequirePermissions("SufiFinance.Accounting.View");

        var portal = context.Menu.GetPortal();
        var portalFinance = portal.Items.FirstOrDefault(item => item.Name == SufiFinanceMenus.PortalGroupName)
            ?? new ApplicationMenuItem(SufiFinanceMenus.PortalGroupName, localizer["Menu:SufiFinance"], icon: "wallet", order: 60);
        if (!portal.Items.Contains(portalFinance))
        {
            portal.AddItem(portalFinance);
        }

        portalFinance.AddItem(new ApplicationMenuItem(
            "SufiFinance.Wallets",
            localizer["Menu:SufiFinance.Wallets"],
            "/panel/portal/finance/wallets",
            "wallet",
            order: 50).RequirePermissions(SufiFinanceWalletsPermissions.Default));

        finance.AddItem(new ApplicationMenuItem(
            "SufiFinance.Wallets.Admin",
            localizer["Menu:SufiFinance.Wallets.Admin"],
            "/panel/finance/wallets",
            "settings",
            order: 4).RequirePermissions(SufiFinanceWalletsPermissions.Admin));

        return Task.CompletedTask;
    }
}
