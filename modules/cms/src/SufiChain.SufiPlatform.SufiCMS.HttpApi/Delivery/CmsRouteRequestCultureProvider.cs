using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Localization;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using SufiChain.SufiPlatform.SufiCMS.Http;
using SufiChain.SufiPlatform.SufiCMS.Site;

namespace SufiChain.SufiPlatform.SufiCMS.Delivery;

/// <summary>
/// Public CMS pages take their culture from the URL prefix. An unprefixed path, including the root, is the
/// site default culture. A culture cookie, time zone cookie, or Accept-Language header does not change it.
/// The editor preview has no prefix; its <c>?culture=</c> query is the page language.
/// Both culture and UI culture are set to that name.
/// The resolved culture is also stored in <see cref="CmsRequestCulture.ItemKey"/> so the host document can emit
/// a matching <c>lang</c>/<c>dir</c> even when the platform does not list the culture among its UI languages.
/// </summary>
public class CmsRouteRequestCultureProvider : RequestCultureProvider
{
    public override async Task<ProviderCultureResult?> DetermineProviderCultureResult(HttpContext httpContext)
    {
        if (!HttpMethods.IsGet(httpContext.Request.Method) && !HttpMethods.IsHead(httpContext.Request.Method))
        {
            return null;
        }

        if (!CMSRouteMatcher.TryMatch(httpContext.Request.Path.Value, out var route) || route.Kind == CmsRouteKind.Share)
        {
            return null;
        }

        try
        {
            var (resolved, scope) = await CmsHttpTenant.TryBeginAsync(httpContext);
            if (!resolved)
            {
                return null;
            }

            using (scope)
            {
                var site = await httpContext.RequestServices.GetRequiredService<IPublicCmsAppService>().GetSiteAsync();
                // The editor preview has no culture prefix. Its ?culture= query is the page language.
                var requested = route.Kind == CmsRouteKind.Preview
                    ? httpContext.Request.Query["culture"].ToString()
                    : route.Culture;
                var name = string.IsNullOrWhiteSpace(requested) ? site.DefaultCulture : requested;
                var culture = MatchCulture(site.Cultures, name)
                    ?? (string.IsNullOrWhiteSpace(route.Culture)
                        ? MatchCulture(site.Cultures, site.DefaultCulture)
                        : null);
                if (culture == null)
                {
                    return null;
                }

                httpContext.Items[CmsRequestCulture.ItemKey] = new CmsRequestCulture
                {
                    Name = culture.Name,
                    IsRightToLeft = culture.IsRightToLeft
                };
                return new ProviderCultureResult(culture.Name, culture.Name);
            }
        }
        catch (Exception ex)
        {
            (httpContext.RequestServices.GetService<ILogger<CmsRouteRequestCultureProvider>>()
                ?? NullLogger<CmsRouteRequestCultureProvider>.Instance)
                .LogWarning(ex, "Could not resolve the CMS culture for {Path}.", httpContext.Request.Path);
            return null;
        }
    }

    private static CmsCultureDto? MatchCulture(IEnumerable<CmsCultureDto> cultures, string? name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return null;
        }

        var exact = cultures.FirstOrDefault(culture => string.Equals(culture.Name, name, StringComparison.OrdinalIgnoreCase));
        if (exact != null)
        {
            return exact;
        }

        return cultures.FirstOrDefault(culture =>
            name.StartsWith(culture.Name + "-", StringComparison.OrdinalIgnoreCase)
            || culture.Name.StartsWith(name + "-", StringComparison.OrdinalIgnoreCase));
    }
}
