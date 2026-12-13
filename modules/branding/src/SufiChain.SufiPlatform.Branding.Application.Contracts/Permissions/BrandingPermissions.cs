using Volo.Abp.Reflection;

namespace SufiChain.SufiPlatform.Branding.Permissions;

/// <summary>
/// Permission constants for the Branding module.
/// </summary>
public static class BrandingPermissions
{
    public const string GroupName = "Branding";

    public static class Branding
    {
        public const string Default = GroupName + ".Branding";
    }

    public static string[] GetAll()
    {
        return ReflectionHelper.GetPublicConstantsRecursively(typeof(BrandingPermissions));
    }
}
