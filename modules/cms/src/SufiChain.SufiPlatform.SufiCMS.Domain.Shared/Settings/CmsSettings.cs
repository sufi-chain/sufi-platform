namespace SufiChain.SufiPlatform.SufiCMS.Settings;

public static class CMSSettings
{
    public const string GroupName = "SufiCMS";

    private const string HooshvaresPrefix = GroupName + ".Hooshvare.";

    public const string HooshvareSiteBuilder = HooshvaresPrefix + "SiteBuilder";
    public const string HooshvareWriter = HooshvaresPrefix + "Writer";
    public const string HooshvareSiteOps = HooshvaresPrefix + "SiteOps";

    public const string EngagementEnabled = GroupName + ".Engagement.Enabled";

    /// <summary>Host-level switch. Off keeps today's single-tenant delivery. On resolves tenant sites by host.</summary>
    public const string PublicHostTenantSites = GroupName + ".PublicHost.TenantSites";
}
