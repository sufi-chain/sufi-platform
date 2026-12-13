using SufiChain.SufiPlatform.Settings;
using Volo.Abp.MultiTenancy;

namespace SufiChain.SufiPlatform.SufiCom.Channels.Email.Settings;

/// <summary>
/// Inbox From name. A stored SMTP default of "Application" is the framework
/// placeholder and is never sent. Order: a real stored name, the tenant
/// branding app name, the tenant name, the host branding name, then the product name.
/// </summary>
public static class EmailFromDisplayName
{
    public const string StoredApplicationDefault = "Application";

    public const string ProductName = "Sufi Platform";

    public const string BrandingAppName = "TenantBranding.AppName";

    public static string Resolve(string? stored, string? tenantAppName, string? tenantName, string? hostBranding)
    {
        return Useful(stored)
            ?? Useful(tenantAppName)
            ?? Useful(tenantName)
            ?? Useful(hostBranding)
            ?? ProductName;
    }

    public static async Task<string> ResolveAsync(
        string? stored,
        ICurrentTenant currentTenant,
        ISettingManager? settingManager)
    {
        if (Useful(stored) != null)
        {
            return stored!.Trim();
        }

        string? tenantAppName = null;
        string? hostBranding = null;
        if (settingManager != null)
        {
            if (currentTenant.Id is Guid tenantId)
            {
                tenantAppName = await settingManager.GetOrNullForTenantAsync(BrandingAppName, tenantId, fallback: false);
            }

            hostBranding = await settingManager.GetOrNullAsync(BrandingAppName, tenantId: null, fallback: true);
        }

        var tenantName = currentTenant.Id.HasValue ? currentTenant.Name : null;
        return Resolve(stored, tenantAppName, tenantName, hostBranding);
    }

    public static string? Useful(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        var trimmed = value.Trim();
        return string.Equals(trimmed, StoredApplicationDefault, StringComparison.OrdinalIgnoreCase)
            ? null
            : trimmed;
    }
}
