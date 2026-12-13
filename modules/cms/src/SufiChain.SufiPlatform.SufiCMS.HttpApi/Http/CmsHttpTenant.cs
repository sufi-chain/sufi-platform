using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Volo.Abp;
using Volo.Abp.MultiTenancy;

namespace SufiChain.SufiPlatform.SufiCMS.Http;

/// <summary>
/// CMS middlewares run before the host's <c>UseMultiTenancy</c> (CORS preflight, robots, redirects), so they
/// resolve the tenant from the request (Branding domain, header, cookie) themselves.
/// </summary>
public static class CmsHttpTenant
{
    /// <returns><c>false</c> when the request names an unknown or inactive tenant; CMS handling must be skipped.</returns>
    public static async Task<(bool Resolved, IDisposable? Scope)> TryBeginAsync(HttpContext context)
    {
        var currentTenant = context.RequestServices.GetRequiredService<ICurrentTenant>();
        if (currentTenant.IsAvailable)
        {
            return (true, null);
        }

        try
        {
            var tenant = await context.RequestServices.GetRequiredService<ITenantConfigurationProvider>().GetAsync();
            return (true, tenant == null ? null : currentTenant.Change(tenant.Id, tenant.Name));
        }
        catch (BusinessException)
        {
            return (false, null);
        }
    }
}
