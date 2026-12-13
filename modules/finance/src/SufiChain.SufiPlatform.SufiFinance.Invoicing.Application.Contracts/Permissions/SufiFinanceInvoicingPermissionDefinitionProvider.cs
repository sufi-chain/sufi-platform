using SufiChain.SufiPlatform.Authorization.Permissions;
using SufiChain.SufiPlatform.SufiFinance.Invoicing.Permissions;
using SufiChain.SufiPlatform.SufiFinance.Localization;
using Volo.Abp.Localization;

namespace SufiChain.SufiPlatform.SufiFinance.Invoicing;

public class SufiFinanceInvoicingPermissionDefinitionProvider : PermissionDefinitionProvider
{
    public override void Define(IPermissionDefinitionContext context)
    {
        var group = context.AddGroup(SufiFinanceInvoicingPermissions.GroupName, L("Permission:SufiFinance.Invoicing"));
        group.AddPermission(SufiFinanceInvoicingPermissions.Default, L("Permission:SufiFinance.Invoicing.View"));
        group.AddPermission(SufiFinanceInvoicingPermissions.Admin, L("Permission:SufiFinance.Invoicing.Admin"));
        group.AddPermission(SufiFinanceInvoicingPermissions.Create, L("Permission:SufiFinance.Invoicing.Create"));
        group.AddPermission(SufiFinanceInvoicingPermissions.ManageLifecycle, L("Permission:SufiFinance.Invoicing.ManageLifecycle"));
    }

    private static LocalizableString L(string name) => LocalizableString.Create<SufiFinanceResource>(name);
}
