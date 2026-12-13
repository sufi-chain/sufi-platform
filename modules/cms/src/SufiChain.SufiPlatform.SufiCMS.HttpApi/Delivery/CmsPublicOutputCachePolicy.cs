using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.OutputCaching;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Primitives;
using SufiChain.SufiPlatform.SufiCMS.Http;
using Volo.Abp.MultiTenancy;

namespace SufiChain.SufiPlatform.SufiCMS.Delivery;

public class SufiCMSOutputCacheOptions
{
    public bool IsEnabled { get; set; } = true;

    /// <summary>Upper bound for staleness of data outside the CMS stamps (for example Branding identity).</summary>
    public TimeSpan Duration { get; set; } = TimeSpan.FromMinutes(10);
}

/// <summary>
/// Caches anonymous GET renders of published CMS routes per host, tenant, path and query. The vary key includes the
/// tenant's CMS content version, so publishing invalidates entries without explicit eviction. Draft routes, signed-in
/// visitors, responses that set cookies, and pages with interactive islands are never cached.
/// </summary>
public sealed class CmsPublicOutputCachePolicy : IOutputCachePolicy
{
    public const string Tag = "sufi-cms-public";

    private static readonly string[] AuthCookieMarkers = { ".AspNetCore.Identity", ".AspNetCore.Cookies", "idsrv", ".AspNetCore.Session" };

    async ValueTask IOutputCachePolicy.CacheRequestAsync(OutputCacheContext context, CancellationToken cancellation)
    {
        var httpContext = context.HttpContext;
        var options = httpContext.RequestServices.GetRequiredService<IOptions<SufiCMSOutputCacheOptions>>().Value;
        if (!options.IsEnabled
            || !(HttpMethods.IsGet(httpContext.Request.Method) || HttpMethods.IsHead(httpContext.Request.Method))
            || !CMSRouteMatcher.TryMatch(httpContext.Request.Path.Value, out var route)
            || route.IsDraft
            || route.Kind is CmsRouteKind.Search or CmsRouteKind.NotFound
            || httpContext.Request.Headers.ContainsKey("Authorization")
            || HasAuthCookie(httpContext.Request))
        {
            return;
        }

        var (resolved, scope) = await CmsHttpTenant.TryBeginAsync(httpContext);
        if (!resolved)
        {
            return;
        }

        using (scope)
        {
            var tenantId = httpContext.RequestServices.GetRequiredService<ICurrentTenant>().Id;
            var version = await httpContext.RequestServices.GetRequiredService<IPublicCmsAppService>().GetContentVersionAsync();

            context.EnableOutputCaching = true;
            context.AllowCacheLookup = true;
            context.AllowCacheStorage = true;
            context.AllowLocking = true;
            context.ResponseExpirationTimeSpan = options.Duration;
            context.CacheVaryByRules.VaryByHost = true;
            context.CacheVaryByRules.QueryKeys = "*";
            context.CacheVaryByRules.VaryByValues["tenant"] = tenantId?.ToString("N") ?? "host";
            context.CacheVaryByRules.VaryByValues["cms"] = version;
            context.Tags.Add(Tag);
        }
    }

    ValueTask IOutputCachePolicy.ServeFromCacheAsync(OutputCacheContext context, CancellationToken cancellation) => ValueTask.CompletedTask;

    ValueTask IOutputCachePolicy.ServeResponseAsync(OutputCacheContext context, CancellationToken cancellation)
    {
        var response = context.HttpContext.Response;
        if (!StringValues.IsNullOrEmpty(response.Headers.SetCookie)
            || context.HttpContext.Items.ContainsKey(CmsDeliveryConsts.NoOutputCacheItemKey)
            || context.HttpContext.User.Identity?.IsAuthenticated == true
            || (response.StatusCode != StatusCodes.Status200OK && response.StatusCode != StatusCodes.Status404NotFound))
        {
            context.AllowCacheStorage = false;
        }

        return ValueTask.CompletedTask;
    }

    private static bool HasAuthCookie(HttpRequest request)
    {
        foreach (var cookie in request.Cookies)
        {
            if (AuthCookieMarkers.Any(marker => cookie.Key.StartsWith(marker, StringComparison.OrdinalIgnoreCase)))
            {
                return true;
            }
        }

        return false;
    }
}
