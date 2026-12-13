using System.Text.Json;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace SufiChain.SufiPlatform.AspNetCore;

/// <summary>
/// Shared host pieces for the exception path and the one public rate-limiter middleware.
/// </summary>
public static class SufiSharedHostPipeline
{
    public const string ErrorPath = "/Error";

    public const string CorrelationHeaderName = "X-Correlation-Id";

    /// <summary>
    /// Installs <c>UseExceptionHandler("/Error")</c>.
    /// Call <see cref="SufiPublicRateLimiter.UseSufiPublicRateLimiter"/> once, after routing.
    /// This method does not add the built-in rate-limiter middleware.
    /// </summary>
    public static IApplicationBuilder UseSharedHostPipeline(this IApplicationBuilder app)
    {
        ArgumentNullException.ThrowIfNull(app);
        app.UseExceptionHandler(ErrorPath);
        return app;
    }

    public static IEndpointRouteBuilder MapSufiErrorEndpoint(this IEndpointRouteBuilder endpoints)
    {
        ArgumentNullException.ThrowIfNull(endpoints);
        endpoints.Map(ErrorPath, WriteProblemDetailsAsync).AllowAnonymous();
        return endpoints;
    }

    public static Task WriteProblemDetailsAsync(HttpContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        var correlationId = context.Request.Headers[CorrelationHeaderName].ToString();
        if (string.IsNullOrWhiteSpace(correlationId))
        {
            correlationId = context.TraceIdentifier;
        }

        context.Response.StatusCode = StatusCodes.Status500InternalServerError;
        context.Response.ContentType = "application/problem+json";
        context.Response.Headers[CorrelationHeaderName] = correlationId;
        var body = JsonSerializer.Serialize(new
        {
            type = "about:blank",
            title = "An unexpected error occurred.",
            status = StatusCodes.Status500InternalServerError,
            correlationId
        });
        return context.Response.WriteAsync(body);
    }
}
