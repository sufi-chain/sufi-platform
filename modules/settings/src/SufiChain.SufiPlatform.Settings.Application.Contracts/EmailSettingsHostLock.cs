namespace SufiChain.SufiPlatform.Settings;

/// <summary>
/// The host console edits platform outbound email. A tenant session stays locked
/// unless the host turned the feature on. The panel config flag does not lock the host.
/// </summary>
public static class EmailSettingsHostLock
{
    public const string HostGroupKey = "PlatformOutboundEmail";
    public const string TenantGroupKey = "EmailSettings";
    public const string SettingsPath = "/panel/admin/settings?section=email";

    public static bool SessionIsLocked(bool tenantIsAvailable, bool featureAllowsChanges) =>
        tenantIsAvailable && !featureAllowsChanges;

    public static string GroupDisplayKey(bool tenantIsAvailable) =>
        tenantIsAvailable ? TenantGroupKey : HostGroupKey;
}
