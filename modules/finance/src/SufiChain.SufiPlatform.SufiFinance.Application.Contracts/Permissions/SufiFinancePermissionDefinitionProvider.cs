using SufiChain.SufiPlatform.Authorization.Permissions;
using SufiChain.SufiPlatform.SufiFinance.Localization;
using Volo.Abp.Localization;

namespace SufiChain.SufiPlatform.SufiFinance.Permissions;

public class SufiFinancePermissionDefinitionProvider : PermissionDefinitionProvider
{
    public override void Define(IPermissionDefinitionContext context)
    {
        var group = context.AddGroup(SufiFinancePermissions.GroupName, L("Permission:SufiFinance"));
        var currencies = group.AddPermission(SufiFinancePermissions.Currencies.Default, L("Permission:SufiFinance.Currencies"));
        currencies.AddChild(SufiFinancePermissions.Currencies.Create, L("Permission:SufiFinance.Currencies.Create"));
        currencies.AddChild(SufiFinancePermissions.Currencies.Edit, L("Permission:SufiFinance.Currencies.Edit"));
        currencies.AddChild(SufiFinancePermissions.Currencies.ChangeStatus, L("Permission:SufiFinance.Currencies.ChangeStatus"));
        currencies.AddChild(SufiFinancePermissions.Currencies.Delete, L("Permission:SufiFinance.Currencies.Delete"));
        group.AddPermission(SufiFinancePermissions.Settings.Manage, L("Permission:SufiFinance.Settings"));

        var accounting = group.AddPermission(SufiFinanceAccountingPermissions.GroupName, L("Permission:SufiFinance.Accounting"));
        accounting.AddChild(SufiFinanceAccountingPermissions.View, L("Permission:SufiFinance.Accounting.View"));
        accounting.AddChild(SufiFinanceAccountingPermissions.ManageChart, L("Permission:SufiFinance.Accounting.ManageChart"));
        accounting.AddChild(SufiFinanceAccountingPermissions.ManageDimensions, L("Permission:SufiFinance.Accounting.ManageDimensions"));
        accounting.AddChild(SufiFinanceAccountingPermissions.ManageFiscalPeriods, L("Permission:SufiFinance.Accounting.ManageFiscalPeriods"));
        accounting.AddChild(SufiFinanceAccountingPermissions.ManageJournals, L("Permission:SufiFinance.Accounting.ManageJournals"));
        accounting.AddChild(SufiFinanceAccountingPermissions.PostEntries, L("Permission:SufiFinance.Accounting.PostEntries"));
    }

    private static LocalizableString L(string name) => LocalizableString.Create<SufiFinanceResource>(name);
}
