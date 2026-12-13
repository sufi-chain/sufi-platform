using Microsoft.AspNetCore.Builder;
using SufiChain.SufiPlatform.SufiCMS.Delivery;

namespace SufiChain.SufiPlatform.SufiCMS.Seo;

public static class CMSSeoApplicationBuilderExtensions
{
    /// <summary>
    /// Serves tenant-aware CMS <c>/robots.txt</c> and <c>/sitemap.xml</c> endpoints.
    /// </summary>
    public static IApplicationBuilder UseSufiCMSSeoEndpoints(this IApplicationBuilder app)
    {
        return app.UseMiddleware<CMSSeoEndpointMiddleware>();
    }

    /// <summary>
    /// Applies active CMS redirect rules before route endpoint execution.
    /// </summary>
    public static IApplicationBuilder UseSufiCMSRedirects(this IApplicationBuilder app)
    {
        return app.UseMiddleware<CMSRedirectMiddleware>();
    }

    /// <summary>
    /// Sends console public URLs to the public host with one 301 when <c>SufiCMS:PublicCutover:Enabled</c> is true.
    /// Register it before <see cref="UseSufiCMSSeoEndpoints"/> so <c>/sitemap.xml</c> redirects and <c>/robots.txt</c> still falls through.
    /// </summary>
    public static IApplicationBuilder UseSufiCMSPublicCutover(this IApplicationBuilder app)
    {
        return app.UseMiddleware<CmsPublicCutoverMiddleware>();
    }

    /// <summary>
    /// Per-tenant CORS and rate limiting for <c>/api/cms/delivery</c>, <c>/cms/assets</c> and <c>/cms/media</c>.
    /// Must run before the host's <c>UseCors</c>.
    /// </summary>
    public static IApplicationBuilder UseSufiCMSDelivery(this IApplicationBuilder app)
    {
        return app.UseMiddleware<CmsDeliveryMiddleware>();
    }

    /// <summary>
    /// Output cache for anonymous published CMS pages (<see cref="CmsPublicOutputCachePolicy"/>); other requests pass through.
    /// </summary>
    public static IApplicationBuilder UseSufiCMSOutputCache(this IApplicationBuilder app)
    {
        return app.UseOutputCache();
    }
}
