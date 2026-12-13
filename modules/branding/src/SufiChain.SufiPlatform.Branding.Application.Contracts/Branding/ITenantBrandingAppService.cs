using System.Threading.Tasks;

namespace SufiChain.SufiPlatform.Branding.Branding;

/// <summary>
/// Reads/writes tenant-aware branding resolved from ABP settings for the current context.
/// Read methods resolve the effective value (tenant override, else global/host default).
/// Write methods set the value for the current tenant (or global when on host).
/// </summary>
public interface ITenantBrandingAppService
{
    /// <summary>Gets the effective branding for the current tenant/host.</summary>
    Task<TenantBrandingDto> GetAsync();

    /// <summary>Sets the branding fields for the current tenant/host.</summary>
    Task UpdateAsync(UpdateTenantBrandingDto input);
}
