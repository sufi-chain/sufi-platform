using Microsoft.AspNetCore.Http;
using SufiChain.SufiPlatform.SufiCMS.Http;

namespace SufiChain.SufiPlatform.SufiCMS.Seo;

public class CMSRedirectMiddleware
{
    private readonly RequestDelegate _next;

    public CMSRedirectMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public virtual async Task InvokeAsync(HttpContext context, IPublicSeoAppService publicSeoAppService)
    {
        if (!HttpMethods.IsGet(context.Request.Method) && !HttpMethods.IsHead(context.Request.Method))
        {
            await _next(context);
            return;
        }

        var path = context.Request.Path.Value;
        if (string.IsNullOrWhiteSpace(path) || IsReservedPath(path))
        {
            await _next(context);
            return;
        }

        PublicRedirectRuleDto? rule = null;
        var (resolved, scope) = await CmsHttpTenant.TryBeginAsync(context);
        if (resolved)
        {
            using (scope)
            {
                rule = await publicSeoAppService.FindRedirectAsync(path);
            }
        }

        if (rule == null)
        {
            await _next(context);
            return;
        }

        context.Response.StatusCode = (int)rule.Type;
        if (rule.Type != RedirectType.Gone)
        {
            context.Response.Headers.Location = rule.ToPath;
        }
    }

    protected virtual bool IsReservedPath(string path)
    {
        return path.StartsWith("/api/", StringComparison.OrdinalIgnoreCase)
            || path.StartsWith("/integration-api/", StringComparison.OrdinalIgnoreCase)
            || path.StartsWith("/cms/", StringComparison.OrdinalIgnoreCase)
            || path.StartsWith("/panel", StringComparison.OrdinalIgnoreCase)
            || path.StartsWith("/account", StringComparison.OrdinalIgnoreCase)
            || path.StartsWith("/swagger", StringComparison.OrdinalIgnoreCase)
            || path.StartsWith("/_framework", StringComparison.OrdinalIgnoreCase)
            || path.StartsWith("/_content", StringComparison.OrdinalIgnoreCase)
            || path.StartsWith("/_blazor", StringComparison.OrdinalIgnoreCase)
            || path.Equals("/robots.txt", StringComparison.OrdinalIgnoreCase)
            || path.Equals("/sitemap.xml", StringComparison.OrdinalIgnoreCase);
    }
}
