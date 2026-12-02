using Microsoft.AspNetCore.Http;

namespace SufiChain.SufiPlatform.AspNetCore.Authentication.Server;

/// <summary>
/// Optional host hook. When complete-login's request tenant is not the token tenant,
/// the host may send the browser to that tenant's primary host.
/// A null result keeps the local return path. Platform hosts (the console) stay put
/// and rely on the tenant cookie.
/// </summary>
public interface ILoginTenantHostRedirect
{
    Task<string?> GetAbsoluteRedirectAsync(HttpContext httpContext, Guid tenantId, string localPath);
}
