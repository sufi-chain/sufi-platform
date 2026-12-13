using Microsoft.AspNetCore.Http;
using SufiChain.SufiPlatform.SufiCMS;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using SufiChain.SufiPlatform.SufiCMS.Http;
using Volo.Abp.MultiTenancy;

namespace SufiChain.SufiPlatform.SufiCMS.Seo;

/// <summary>
/// When the cutover is enabled, public console URLs answer with one 301 to the public host.
/// <c>/robots.txt</c> stays on the console. Panel, API, account, connect, knowledge base, preview, and share stay too.
/// </summary>
public class CmsPublicCutoverMiddleware
{
    private readonly RequestDelegate _next;

    public CmsPublicCutoverMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public virtual async Task InvokeAsync(
        HttpContext context,
        IOptions<CmsPublicCutoverOptions> options,
        ICmsPublicOriginProvider origins)
    {
        if (!HttpMethods.IsGet(context.Request.Method) && !HttpMethods.IsHead(context.Request.Method))
        {
            await _next(context);
            return;
        }

        var configured = options.Value;
        if (!configured.Enabled)
        {
            await _next(context);
            return;
        }

        var origin = origins.GetPublicOrigin(context);
        var rules = await LoadRulesAsync(context, configured, context.Request.Path.Value);
        if (!CmsPublicCutover.TryRedirectToOrigin(configured, origin, context.Request.Path.Value, context.Request.QueryString.Value, rules, out var location))
        {
            await _next(context);
            return;
        }

        context.Response.StatusCode = StatusCodes.Status301MovedPermanently;
        context.Response.Headers.Location = location;
    }

    private static async Task<IReadOnlyDictionary<string, string>?> LoadRulesAsync(HttpContext context, CmsPublicCutoverOptions options, string? path)
    {
        if (context.RequestServices.GetService<IPublicSeoAppService>() is not { } seo
            || context.RequestServices.GetService<ICurrentTenant>() == null
            || !CmsPublicCutover.TryGetSite(options, context.Request.Host.Host, out _))
        {
            return null;
        }

        var (resolved, scope) = await CmsHttpTenant.TryBeginAsync(context);
        if (!resolved)
        {
            return null;
        }

        using (scope)
        {
            var rules = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            var current = CmsPublicCutover.Normalize(path);
            for (var hop = 0; hop < 8; hop++)
            {
                var rule = await seo.FindRedirectAsync(current);
                if (rule == null || rule.Type == RedirectType.Gone || string.IsNullOrWhiteSpace(rule.ToPath))
                {
                    break;
                }

                if (!rules.TryAdd(current, rule.ToPath))
                {
                    break;
                }

                if (Uri.TryCreate(rule.ToPath, UriKind.Absolute, out var absolute)
                    && (absolute.Scheme == Uri.UriSchemeHttp || absolute.Scheme == Uri.UriSchemeHttps))
                {
                    current = CmsPublicCutover.Normalize(absolute.AbsolutePath);
                }
                else
                {
                    current = CmsPublicCutover.Normalize(rule.ToPath);
                }
            }

            return rules;
        }
    }
}
