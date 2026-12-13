using SufiChain.SufiPlatform.Authorization.Permissions;
using SufiChain.SufiPlatform.SufiCRM.Features;
using SufiChain.SufiPlatform.SufiCRM.Localization;
using Volo.Abp.Localization;

namespace SufiChain.SufiPlatform.SufiCRM.Permissions;

public class CrmDealPermissionDefinitionProvider : PermissionDefinitionProvider
{
    public override void Define(IPermissionDefinitionContext context)
    {
        AddCrud(context, CrmDealPermissions.Companies.Default, "Permission:SufiCRM.Companies");
        AddCrud(context, CrmDealPermissions.Deals.Default, "Permission:SufiCRM.Deals");
        AddCrud(context, CrmDealPermissions.Pipelines.Default, "Permission:SufiCRM.Pipelines");
        AddCrud(context, CrmDealPermissions.Activities.Default, "Permission:SufiCRM.Activities");
    }

    private static void AddCrud(IPermissionDefinitionContext context, string groupName, string displayKey)
    {
        var group = context.AddGroup(groupName, L(displayKey));
        var permission = group.AddPermission(groupName, L(displayKey + ".Default"))
            .RequireFeatures(SufiCrmDealFeatures.Enable);
        permission.AddChild(groupName + ".Create", L(displayKey + ".Create")).RequireFeatures(SufiCrmDealFeatures.Enable);
        permission.AddChild(groupName + ".Edit", L(displayKey + ".Edit")).RequireFeatures(SufiCrmDealFeatures.Enable);
        permission.AddChild(groupName + ".Delete", L(displayKey + ".Delete")).RequireFeatures(SufiCrmDealFeatures.Enable);
    }

    private static LocalizableString L(string name) => LocalizableString.Create<CrmResource>(name);
}
