using SufiChain.SufiPlatform.SufiFinance.Invoicing.Permissions;
using SufiChain.SufiPlatform.SufiFinance.Blazor.Menus;
using SufiChain.SufiPlatform.SufiFinance.Localization;
using SufiChain.SufiPlatform.UI.Navigation;

namespace SufiChain.SufiPlatform.SufiFinance.Invoicing.Blazor.Menus;

public class SufiFinanceInvoicingMenuContributor : IMenuContributor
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
            "SufiFinance.Invoicing",
            localizer["Menu:SufiFinance.Invoicing"],
            "/panel/portal/finance/invoices",
            "receipt",
            order: 70).RequirePermissions(SufiFinanceInvoicingPermissions.Default));

        finance.AddItem(new ApplicationMenuItem(
            "SufiFinance.Invoicing.Admin",
            localizer["Menu:SufiFinance.Invoicing.Admin"],
            "/panel/finance/invoices",
            "settings",
            order: 2).RequirePermissions(SufiFinanceInvoicingPermissions.Admin));

        return Task.CompletedTask;
    }
}
