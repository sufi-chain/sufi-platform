using Microsoft.Extensions.DependencyInjection;
using SufiChain.SufiPlatform.SufiFinance.Localization;
using SufiChain.SufiPlatform.SufiFinance.Blazor.Menus;
using SufiChain.SufiPlatform.SufiFinance.Payments.Permissions;
using SufiChain.SufiPlatform.UI.Navigation;
using Volo.Abp.Settings;

namespace SufiChain.SufiPlatform.SufiFinance.Payments.Blazor.Menus;

public class SufiFinancePaymentsMenuContributor : IMenuContributor
{
    public async Task ConfigureMenuAsync(MenuConfigurationContext context)
    {
        if (context.Menu.Name != StandardMenus.Main)
        {
            return;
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
            "SufiFinance.Payments.Deposit",
            localizer["Menu:SufiFinance.Payments.Deposit"],
            "/panel/portal/finance/deposit",
            "credit-card",
            order: 10).RequirePermissions(SufiFinancePaymentsPermissions.Default));

        portalFinance.AddItem(new ApplicationMenuItem(
            "SufiFinance.Payments.Result",
            localizer["Menu:SufiFinance.Payments.Result"],
            "/panel/portal/finance/payment/result",
            "receipt",
            order: 15).RequirePermissions(SufiFinancePaymentsPermissions.Default));

        finance.AddItem(new ApplicationMenuItem(
            "SufiFinance.Payments.Admin",
            localizer["Menu:SufiFinance.Payments.Admin"],
            "/panel/finance/payments",
            "receipt",
            order: 3).RequirePermissions(SufiFinancePaymentsPermissions.Admin));

        var administration = context.Menu.GetAdministration();
        var setup = administration.Items.FirstOrDefault(item => item.Name == "SufiFinance.Setup")
            ?? new ApplicationMenuItem("SufiFinance.Setup", localizer["Menu:SufiFinance"], icon: "wallet", order: 8)
            {
                IsCollapsed = false
            };
        if (!administration.Items.Contains(setup))
        {
            administration.AddItem(setup);
        }

        setup.AddItem(new ApplicationMenuItem(
            "SufiFinance.Payments.Gateways",
            localizer["Menu:SufiFinance.Payments.Gateways"],
            "/panel/admin/finance/payments/gateways",
            "settings",
            order: 3).RequirePermissions(SufiFinancePaymentsPermissions.ManageGateways));

        // FIN-46: hide the reconciliation sidebar entry while recovery is off.
        // GetService: unit hosts that build menus without ISettingProvider treat recovery as off.
        var settings = context.ServiceProvider.GetService<ISettingProvider>();
        if (settings != null && await settings.IsTrueAsync(ZarinPalRecoverySettings.Enabled))
        {
            setup.AddItem(new ApplicationMenuItem(
                "SufiFinance.Payments.ZarinPalReconciliation",
                localizer["Menu:SufiFinance.Payments.ZarinPalReconciliation"],
                "/panel/admin/finance/payments/zarinpal-reconciliation",
                "scale",
                order: 4).RequirePermissions(SufiFinancePaymentsPermissions.Reconcile));
        }

        setup.AddItem(new ApplicationMenuItem(
            "SufiFinance.Payments.Virtual",
            localizer["Menu:SufiFinance.Payments.Virtual"],
            "/panel/admin/finance/payments/virtual",
            "check-circle",
            order: 5).RequirePermissions(SufiFinancePaymentsPermissions.Admin));
    }
}
