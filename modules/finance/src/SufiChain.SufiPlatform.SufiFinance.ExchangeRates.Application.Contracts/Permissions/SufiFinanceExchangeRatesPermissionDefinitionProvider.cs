using SufiChain.SufiPlatform.SufiFinance.ExchangeRates.Permissions;
using SufiChain.SufiPlatform.SufiFinance.Localization;
using Volo.Abp.Authorization.Permissions;
using Volo.Abp.Localization;

namespace SufiChain.SufiPlatform.SufiFinance.ExchangeRates;

public class SufiFinanceExchangeRatesPermissionDefinitionProvider : PermissionDefinitionProvider
{
    public override void Define(IPermissionDefinitionContext context)
    {
        var group = context.AddGroup(SufiFinanceExchangeRatesPermissions.GroupName, L("Permission:SufiFinance.ExchangeRates"));
        group.AddPermission(SufiFinanceExchangeRatesPermissions.Default, L("Permission:SufiFinance.ExchangeRates.View"));

        // sufi-chain#483: exchange rates and providers are tenant-scoped (IMultiTenant). A tenant manages its own rows
        // when its role holds the manage permissions, so every permission here is available on both sides. #408 had
        // made the admin ones host-only; that was reverted by the PMO decision on 2026-10-19.
        // Admin is kept so existing grant rows stay valid, but nothing checks it any more: the admin page and its
        // menu entry need View, and each write needs ManageRates or ManageProviders.
        group.AddPermission(SufiFinanceExchangeRatesPermissions.Admin, L("Permission:SufiFinance.ExchangeRates.Admin"));
        group.AddPermission(SufiFinanceExchangeRatesPermissions.ManageProviders, L("Permission:SufiFinance.ExchangeRates.ManageProviders"));
        group.AddPermission(SufiFinanceExchangeRatesPermissions.ManageRates, L("Permission:SufiFinance.ExchangeRates.ManageRates"));
    }

    private static LocalizableString L(string name) => LocalizableString.Create<SufiFinanceResource>(name);
}
