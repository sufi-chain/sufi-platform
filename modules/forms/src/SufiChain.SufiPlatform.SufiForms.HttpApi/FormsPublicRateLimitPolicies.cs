using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.DependencyInjection;

namespace SufiChain.SufiPlatform.SufiForms;

/// <summary>
/// Names match <c>PublicRateLimitPolicies</c> in the console host limiter.
/// </summary>
public static class FormsPublicRateLimitPolicies
{
    public const string Submit = "FormsPublicSubmit";
}

public static class FormsPublicRateLimiterExtensions
{
    public const int SubmitPermitLimit = 10;

    public static readonly TimeSpan SubmitWindow = TimeSpan.FromMinutes(1);

    public static IServiceCollection AddFormsPublicSubmitRateLimiter(this IServiceCollection services)
    {
        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            options.AddPolicy(FormsPublicRateLimitPolicies.Submit, httpContext =>
                RateLimitPartition.GetFixedWindowLimiter(
                    httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                    _ => new FixedWindowRateLimiterOptions
                    {
                        PermitLimit = SubmitPermitLimit,
                        Window = SubmitWindow,
                        QueueLimit = 0,
                        AutoReplenishment = true
                    }));
        });
        return services;
    }
}
