using SufiChain.SufiPlatform.Authorization.Permissions;
using SufiChain.SufiPlatform.SufiFinance.Localization;
using SufiChain.SufiPlatform.SufiFinance.Wallets.Permissions;
using Volo.Abp.Localization;

namespace SufiChain.SufiPlatform.SufiFinance.Wallets;

public class SufiFinanceWalletsPermissionDefinitionProvider : PermissionDefinitionProvider
{
    public override void Define(IPermissionDefinitionContext context)
    {
        var group = context.AddGroup(SufiFinanceWalletsPermissions.GroupName, L("Permission:SufiFinance.Wallets"));
        group.AddPermission(SufiFinanceWalletsPermissions.Default, L("Permission:SufiFinance.Wallets.View"));
        group.AddPermission(SufiFinanceWalletsPermissions.Admin, L("Permission:SufiFinance.Wallets.Admin"));
        group.AddPermission(SufiFinanceWalletsPermissions.ManualCredit, L("Permission:SufiFinance.Wallets.ManualCredit"));
        group.AddPermission(SufiFinanceWalletsPermissions.ManualDebit, L("Permission:SufiFinance.Wallets.ManualDebit"));
    }

    private static LocalizableString L(string name) => LocalizableString.Create<SufiFinanceResource>(name);
}
