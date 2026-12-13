using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Localization;

namespace SufiChain.SufiPlatform.HelpDesk.KnowledgeBase;

/// <summary>
/// Public knowledge-base pages take their culture from the URL language segment
/// (<c>/kb/{project}/{language}/...</c>), not from the console language cookie.
/// </summary>
public class KbRouteRequestCultureProvider : RequestCultureProvider
{
    public override Task<ProviderCultureResult?> DetermineProviderCultureResult(HttpContext httpContext)
    {
        if (!HttpMethods.IsGet(httpContext.Request.Method) && !HttpMethods.IsHead(httpContext.Request.Method))
        {
            return Null();
        }

        if (!KbPublicPath.TryGetDocumentCulture(httpContext.Request.Path.Value, out var culture))
        {
            return Null();
        }

        httpContext.Items[KbPublicDocumentCulture.ItemKey] = culture;
        return Task.FromResult<ProviderCultureResult?>(new ProviderCultureResult(culture.Name, culture.Name));
    }

    private static Task<ProviderCultureResult?> Null()
    {
        return Task.FromResult<ProviderCultureResult?>(null);
    }
}
