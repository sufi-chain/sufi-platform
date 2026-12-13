using SufiChain.SufiPlatform.SufiFinance.Localization;
using Volo.Abp.Authorization.Permissions;
using Volo.Abp.Localization;
using Volo.Abp.MultiTenancy;

namespace SufiChain.SufiPlatform.SufiFinance.Payments.Permissions;

public class SufiFinancePaymentsPermissionDefinitionProvider : PermissionDefinitionProvider
{
    public override void Define(IPermissionDefinitionContext context)
    {
        var group = context.AddGroup(SufiFinancePaymentsPermissions.GroupName, L("Permission:SufiFinance.Payments"));
        group.AddPermission(SufiFinancePaymentsPermissions.Default, L("Permission:SufiFinance.Payments.View"));
        group.AddPermission(SufiFinancePaymentsPermissions.Admin, L("Permission:SufiFinance.Payments.Admin"));
        group.AddPermission(SufiFinancePaymentsPermissions.ManageGateways, L("Permission:SufiFinance.Payments.ManageGateways"));
        group.AddPermission(SufiFinancePaymentsPermissions.Refund, L("Permission:SufiFinance.Payments.Refund"));
        group.AddPermission(
            SufiFinancePaymentsPermissions.Reconcile,
            L("Permission:SufiFinance.Payments.Reconcile"),
            multiTenancySide: MultiTenancySides.Host);
    }

    private static LocalizableString L(string name) => LocalizableString.Create<SufiFinanceResource>(name);
}
