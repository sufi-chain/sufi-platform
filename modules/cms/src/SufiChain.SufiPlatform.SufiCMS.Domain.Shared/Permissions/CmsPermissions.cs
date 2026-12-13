namespace SufiChain.SufiPlatform.SufiCMS.Permissions;

public static class CMSPermissions
{
    public const string GroupName = "SufiCMS";

    public static class Pages
    {
        public const string Default = GroupName + ".Pages";
        public const string Create = Default + ".Create";
        public const string Edit = Default + ".Edit";
        public const string Delete = Default + ".Delete";
        public const string Publish = Default + ".Publish";
        public const string EditScripts = Default + ".EditScripts";
        public const string Review = Default + ".Review";
    }

    public static class SiteSettings
    {
        public const string Default = GroupName + ".SiteSettings";
        public const string EditDesignSystem = Default + ".EditDesignSystem";
    }

    public static class Media
    {
        public const string Default = GroupName + ".Media";
        public const string Upload = Default + ".Upload";
        public const string Generate = Default + ".Generate";
    }

    public static class Webhooks
    {
        public const string Default = GroupName + ".Webhooks";
    }

    public static class SiteTransfer
    {
        public const string Default = GroupName + ".SiteTransfer";
    }

    public static class Seo
    {
        public const string Default = GroupName + ".Seo";
        public const string ManageRedirects = Default + ".ManageRedirects";
        public const string ManageRobots = Default + ".ManageRobots";
    }

    public static class Analytics
    {
        public const string Default = GroupName + ".Analytics";
    }

    public static class Engagement
    {
        public const string Default = GroupName + ".Engagement";
        public const string Moderate = Default + ".Moderate";
    }

    /// <summary>
    /// Read scope for the public host. It is not a parent of page, SEO, or webhook permissions.
    /// </summary>
    public static class Settings
    {
        public const string Manage = GroupName + ".Settings";
    }

    public static class Delivery
    {
        public const string Read = GroupName + ".Delivery.Read";
    }

    /// <summary>
    /// True when the grant contains the delivery read permission and no other SufiCMS permission.
    /// </summary>
    public static bool IsReadOnlyDeliveryGrant(IEnumerable<string>? permissions)
    {
        var granted = permissions?
            .Where(permission => !string.IsNullOrWhiteSpace(permission))
            .ToHashSet(StringComparer.Ordinal) ?? new HashSet<string>(StringComparer.Ordinal);
        if (!granted.Contains(Delivery.Read))
        {
            return false;
        }

        var writes = new HashSet<string>(GetAll().Where(permission => !string.Equals(permission, Delivery.Read, StringComparison.Ordinal)), StringComparer.Ordinal);
        return granted.All(permission => !writes.Contains(permission));
    }

    public static string[] GetAll() =>
    [
        Pages.Default, Pages.Create, Pages.Edit, Pages.Delete, Pages.Publish, Pages.EditScripts, Pages.Review,
        SiteSettings.Default, SiteSettings.EditDesignSystem,
        Media.Default, Media.Upload, Media.Generate,
        Webhooks.Default,
        SiteTransfer.Default,
        Seo.Default, Seo.ManageRedirects, Seo.ManageRobots,
        Analytics.Default,
        Engagement.Default, Engagement.Moderate,
        Settings.Manage,
        Delivery.Read
    ];
}
