using SufiChain.SufiPlatform.Authorization.Permissions;
using SufiChain.SufiPlatform.SufiCRM.Localization;
using Volo.Abp.Localization;

namespace SufiChain.SufiPlatform.SufiCRM.Permissions;

/// <summary>
/// Registers the SufiCRM product-family parent group so submodule groups
/// (e.g. <c>SufiCRM.Contacts</c>) nest under it in the permissions UI.
/// </summary>
public class CrmPermissionDefinitionProvider : PermissionDefinitionProvider
{
    public override void Define(IPermissionDefinitionContext context)
    {
        context.AddGroup(CrmPermissions.GroupName, L("Permission:SufiCRM"));
    }

    private static LocalizableString L(string name)
    {
        return LocalizableString.Create<CrmResource>(name);
    }
}
