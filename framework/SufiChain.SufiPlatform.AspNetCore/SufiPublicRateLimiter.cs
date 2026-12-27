using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.DependencyInjection;

namespace SufiChain.SufiPlatform.AspNetCore;

/// <summary>
/// Named public policies used by <c>[EnableRateLimiting]</c>.
/// Hosts apply them with a single <see cref="UseSufiPublicRateLimiter"/> call.
/// A second built-in rate-limiter middleware replaces this one and drops the policies.
/// </summary>
public static class SufiPublicRateLimiter
{
    public const string SufiWorksPublicSearch = "SufiWorksPublicSearch";

    public const string SufiWorksPublicChat = "SufiWorksPublicChat";

    public const string LicenseServerAnonymous = "LicenseServerAnonymous";

    public const string FormsPublicSubmit = "FormsPublicSubmit";

    public static readonly string[] PolicyNames =
    [
        SufiWorksPublicSearch,
        SufiWorksPublicChat,
        LicenseServerAnonymous,
        FormsPublicSubmit
    ];

    public static IServiceCollection AddSufiPublicRateLimiter(
        this IServiceCollection services,
        int permitLimit = 60,
        TimeSpan? window = null)
    {
        ArgumentNullException.ThrowIfNull(services);
        if (services.Any(descriptor => descriptor.ServiceType == typeof(SufiPublicRateLimiterMarker)))
        {
            return services;
        }

        services.AddSingleton<SufiPublicRateLimiterMarker>();
        var limit = permitLimit <= 0 ? 60 : permitLimit;
        var rateWindow = window is null || window.Value <= TimeSpan.Zero
            ? TimeSpan.FromMinutes(1)
            : window.Value;

        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            foreach (var name in PolicyNames)
            {
                options.AddPolicy(name, httpContext => Partition(httpContext, limit, rateWindow));
            }
        });
        return services;
    }

    private sealed class SufiPublicRateLimiterMarker
    {
    }

    public static IApplicationBuilder UseSufiPublicRateLimiter(this IApplicationBuilder app)
    {
        ArgumentNullException.ThrowIfNull(app);
        return app.UseRateLimiter();
    }

    private static RateLimitPartition<string> Partition(HttpContext httpContext, int permitLimit, TimeSpan window)
    {
        var address = httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";
        return RateLimitPartition.GetFixedWindowLimiter(
            address,
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = permitLimit,
                Window = window,
                QueueLimit = 0,
                AutoReplenishment = true
            });
    }
}
