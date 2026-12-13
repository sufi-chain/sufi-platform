using SufiChain.SufiPlatform.SufiFinance.ExchangeRates.Permissions;
using SufiChain.SufiPlatform.SufiFinance.Blazor.Menus;
using SufiChain.SufiPlatform.SufiFinance.Localization;
using SufiChain.SufiPlatform.UI.Navigation;

namespace SufiChain.SufiPlatform.SufiFinance.ExchangeRates.Blazor.Menus;

public class SufiFinanceExchangeRatesMenuContributor : IMenuContributor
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
            "SufiFinance.ExchangeRates",
            localizer["Menu:SufiFinance.ExchangeRates"],
            "/panel/portal/finance/exchange-rates",
            "currency-exchange",
            order: 90).RequirePermissions(SufiFinanceExchangeRatesPermissions.Default));

        finance.AddItem(new ApplicationMenuItem(
            "SufiFinance.ExchangeRates.Admin",
            localizer["Menu:SufiFinance.ExchangeRates.Admin"],
            "/panel/finance/exchange-rates",
            "settings",
            order: 5).RequirePermissions(SufiFinanceExchangeRatesPermissions.Default)); // sufi-chain#483

        return Task.CompletedTask;
    }
}
