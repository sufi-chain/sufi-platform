using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace SufiChain.SufiPlatform.OpenIddict;

public static class OpenIddictTokenRateLimiter
{
    public const string PolicyName = "OpenIddictToken";

    public const string ClientIdItemKey = "Sufi.OpenIddict.TokenClientId";

    public static IServiceCollection AddOpenIddictTokenRateLimiter(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        var configured = configuration.GetSection(OpenIddictTokenRateLimitOptions.SectionName)
            .Get<OpenIddictTokenRateLimitOptions>() ?? new OpenIddictTokenRateLimitOptions();
        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            options.AddPolicy(PolicyName, httpContext => Partition(httpContext, configured));
        });
        services.TryAddEnumerable(ServiceDescriptor.Singleton<IStartupFilter, OpenIddictTokenClientIdStartupFilter>());
        return services;
    }

    public static IApplicationBuilder UseOpenIddictTokenClientId(this IApplicationBuilder app)
    {
        return app.Use(async (context, next) =>
        {
            await CaptureClientIdAsync(context);
            await next();
        });
    }

    internal static RateLimitPartition<string> Partition(HttpContext httpContext, OpenIddictTokenRateLimitOptions configured)
    {
        if (!configured.Enabled || configured.PermitLimit <= 0)
        {
            return RateLimitPartition.GetNoLimiter("disabled");
        }

        var address = httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";
        var clientId = httpContext.Items[ClientIdItemKey] as string ?? string.Empty;
        var windowSeconds = configured.WindowSeconds <= 0 ? 60 : configured.WindowSeconds;
        var queueLimit = configured.QueueLimit < 0 ? 0 : configured.QueueLimit;
        return RateLimitPartition.GetFixedWindowLimiter(
            address + "\n" + clientId,
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = configured.PermitLimit,
                Window = TimeSpan.FromSeconds(windowSeconds),
                QueueLimit = queueLimit,
                AutoReplenishment = true
            });
    }

    internal static async Task CaptureClientIdAsync(HttpContext context)
    {
        if (!HttpMethods.IsPost(context.Request.Method) ||
            !context.Request.Path.Equals("/connect/token", StringComparison.OrdinalIgnoreCase) ||
            !context.Request.HasFormContentType)
        {
            return;
        }

        context.Request.EnableBuffering();
        var form = await context.Request.ReadFormAsync(context.RequestAborted);
        context.Items[ClientIdItemKey] = form["client_id"].ToString();
        if (context.Request.Body.CanSeek)
        {
            context.Request.Body.Position = 0;
        }
    }

    private sealed class OpenIddictTokenClientIdStartupFilter : IStartupFilter
    {
        public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next)
        {
            return app =>
            {
                app.UseOpenIddictTokenClientId();
                next(app);
            };
        }
    }
}
