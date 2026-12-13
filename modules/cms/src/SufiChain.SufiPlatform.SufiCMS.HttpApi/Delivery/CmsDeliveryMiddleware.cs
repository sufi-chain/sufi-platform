using System.Net;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Primitives;
using SufiChain.SufiPlatform.SufiCMS.Http;

namespace SufiChain.SufiPlatform.SufiCMS.Delivery;

public class SufiCMSDeliveryOptions
{
    /// <summary>Requests per client IP per minute on the delivery API; 0 disables limiting.</summary>
    public int PermitsPerMinute { get; set; } = 300;

    /// <summary>
    /// When true, an authenticated client token (no user id) must carry <see cref="CmsDeliveryConsts.ReadScope"/>
    /// or <see cref="CmsDeliveryConsts.PreviewScope"/>. Stays false so anonymous reads and existing clients keep working.
    /// </summary>
    public bool RequireReadScopeForClientTokens { get; set; }
}

/// <summary>
/// Per-tenant CORS (origins from Site Settings) for the delivery API, assets and media, plus a per-IP rate limit
/// on the delivery API. Runs before the host's global CORS middleware so tenant origins apply to preflights.
/// </summary>
public class CmsDeliveryMiddleware : IDisposable
{
    private const string AllowedMethods = "GET, HEAD, OPTIONS";
    private const string AllowedHeaders = "Authorization, Content-Type, If-None-Match, __tenant, Accept-Language";

    private readonly RequestDelegate _next;
    private readonly PartitionedRateLimiter<HttpContext>? _limiter;

    public CmsDeliveryMiddleware(RequestDelegate next, IOptions<SufiCMSDeliveryOptions> options)
    {
        _next = next;
        var permits = options.Value.PermitsPerMinute;
        if (permits > 0)
        {
            _limiter = PartitionedRateLimiter.Create<HttpContext, string>(context =>
                RateLimitPartition.GetFixedWindowLimiter(
                    (context.Connection.RemoteIpAddress ?? IPAddress.None).ToString(),
                    _ => new FixedWindowRateLimiterOptions { PermitLimit = permits, Window = TimeSpan.FromMinutes(1), QueueLimit = 0 }));
        }
    }

    public virtual async Task InvokeAsync(HttpContext context, IPublicCmsAppService publicCmsAppService)
    {
        var path = context.Request.Path;
        var isDelivery = path.StartsWithSegments(CmsDeliveryConsts.PathPrefix, StringComparison.OrdinalIgnoreCase);
        var isPublicFile = path.StartsWithSegments(CmsDeliveryConsts.MediaPathPrefix, StringComparison.OrdinalIgnoreCase)
                           || path.StartsWithSegments(CmsDeliveryConsts.AssetPathPrefix, StringComparison.OrdinalIgnoreCase);
        if (!isDelivery && !isPublicFile)
        {
            await _next(context);
            return;
        }

        if (isDelivery && _limiter != null)
        {
            using var lease = await _limiter.AcquireAsync(context);
            if (!lease.IsAcquired)
            {
                context.Response.StatusCode = StatusCodes.Status429TooManyRequests;
                context.Response.Headers.RetryAfter = "60";
                return;
            }

            await HandleAsync(context, publicCmsAppService);
            return;
        }

        await HandleAsync(context, publicCmsAppService);
    }

    protected virtual async Task HandleAsync(HttpContext context, IPublicCmsAppService publicCmsAppService)
    {
        var origin = context.Request.Headers.Origin.ToString();
        if (string.IsNullOrEmpty(origin))
        {
            await _next(context);
            return;
        }

        var isPreflight = HttpMethods.IsOptions(context.Request.Method)
                          && !StringValues.IsNullOrEmpty(context.Request.Headers.AccessControlRequestMethod);

        var allowed = false;
        var (resolved, scope) = await CmsHttpTenant.TryBeginAsync(context);
        if (resolved)
        {
            using (scope)
            {
                var site = await publicCmsAppService.GetSiteAsync();
                allowed = CmsPublicFontCors.Allows(origin, site.PublicHosts, site.DeliveryCorsOrigins);
            }
        }

        context.Response.Headers.Append("Vary", "Origin");
        if (allowed)
        {
            context.Response.Headers.AccessControlAllowOrigin = origin;
            context.Response.Headers.AccessControlExposeHeaders = "ETag, " + CmsDeliveryConsts.StampHeader;
        }

        if (isPreflight)
        {
            if (allowed)
            {
                context.Response.Headers.AccessControlAllowMethods = AllowedMethods;
                context.Response.Headers.AccessControlAllowHeaders = AllowedHeaders;
                context.Response.Headers.AccessControlMaxAge = "600";
            }

            context.Response.StatusCode = StatusCodes.Status204NoContent;
            return;
        }

        await _next(context);
    }

    protected static bool IsAllowed(string origin, IReadOnlyCollection<string> allowedOrigins)
    {
        return CmsPublicFontCors.Allows(origin, publicHosts: Array.Empty<string>(), allowedOrigins);
    }

    public void Dispose() => _limiter?.Dispose();
}
