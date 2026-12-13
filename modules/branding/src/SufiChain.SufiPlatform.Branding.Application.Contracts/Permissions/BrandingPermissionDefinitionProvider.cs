using SufiChain.SufiPlatform.Authorization.Permissions;
using SufiChain.SufiPlatform.Branding.Localization;

using Volo.Abp.Localization;
namespace SufiChain.SufiPlatform.Branding.Permissions;

/// <summary>
/// Registers Branding permissions. Branding is available on both host and tenant sides.
/// </summary>
public class BrandingPermissionDefinitionProvider : PermissionDefinitionProvider
{
    public override void Define(IPermissionDefinitionContext context)
    {
        var group = context.AddGroup(
            BrandingPermissions.GroupName,
            L("Permission:Branding"));

        group.AddPermission(
            BrandingPermissions.Branding.Default,
            L("Permission:Branding"));
    }

    private static LocalizableString L(string name)
    {
        return LocalizableString.Create<SufiBrandingResource>(name);
    }
}
