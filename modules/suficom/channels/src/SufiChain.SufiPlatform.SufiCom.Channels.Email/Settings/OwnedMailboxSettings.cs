using SufiChain.SufiPlatform.Settings;
using Volo.Abp.DependencyInjection;
using Volo.Abp.MultiTenancy;

namespace SufiChain.SufiPlatform.SufiCom.Channels.Email.Settings;

/// <summary>
/// Inbound mailbox credentials are never inherited. The host reads Global rows.
/// A tenant reads only its own Tenant rows.
/// </summary>
public class OwnedMailboxSettings : ITransientDependency
{
    private readonly ISettingManager _settings;
    private readonly ICurrentTenant _tenant;

    public OwnedMailboxSettings(ISettingManager settings, ICurrentTenant tenant)
    {
        _settings = settings;
        _tenant = tenant;
    }

    public virtual async Task<string?> GetAsync(string name)
    {
        if (_tenant.Id == null)
        {
            return await _settings.GetOrNullAsync(name, tenantId: null, fallback: false);
        }

        return await _settings.GetOrNullForTenantAsync(name, _tenant.Id.Value, fallback: false);
    }

    public virtual async Task<bool> IsTrueAsync(string name)
    {
        var value = await GetAsync(name);
        return string.Equals(value, "true", StringComparison.OrdinalIgnoreCase) || value == "1";
    }

    public virtual async Task<int> GetIntAsync(string name)
    {
        var value = await GetAsync(name);
        return int.TryParse(value, out var parsed) ? parsed : 0;
    }
}

public static class InboundReplyOwnership
{
    public static bool MayOpenSessionHere(Guid? pollerTenantId, Guid? owningTenantId) =>
        owningTenantId == null || pollerTenantId == owningTenantId;
}
