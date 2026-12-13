using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Options;

namespace SufiChain.SufiPlatform.SufiCMS.Seo;

/// <summary>
/// Public origin for the console request that cutover would send visitors to.
/// The default reads <see cref="CmsPublicCutoverOptions.Sites"/>. A later host lookup can replace this registration.
/// Cutover stays off until <see cref="CmsPublicCutoverOptions.Enabled"/> is true. This type does not read that switch.
/// </summary>
public interface ICmsPublicOriginProvider
{
    /// <summary>Origin for the current console request, or null when this host is not a cutover console.</summary>
    string? GetPublicOrigin(HttpContext context);
}

/// <summary>Reads <see cref="CmsPublicCutoverSite.PublicOrigin"/> for the request host. Does not query a tenant store.</summary>
public class CmsPublicCutoverSiteOriginProvider : ICmsPublicOriginProvider
{
    private readonly IOptions<CmsPublicCutoverOptions> _options;

    public CmsPublicCutoverSiteOriginProvider(IOptions<CmsPublicCutoverOptions> options)
    {
        _options = options;
    }

    public virtual string? GetPublicOrigin(HttpContext context)
    {
        if (context == null)
        {
            return null;
        }

        return CmsPublicCutover.TryMatchSite(_options.Value, context.Request.Host.Host, out var site)
            ? CmsPublicCutover.NormalizeOrigin(site.PublicOrigin)
            : null;
    }
}
