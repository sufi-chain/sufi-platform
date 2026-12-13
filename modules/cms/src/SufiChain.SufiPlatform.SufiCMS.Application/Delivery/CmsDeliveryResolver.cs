using SufiChain.SufiPlatform.SufiCMS.Seo;
using SufiChain.SufiPlatform.SufiCMS.Site;

namespace SufiChain.SufiPlatform.SufiCMS.Delivery;

public sealed class CmsDeliveryRoutePlan
{
    public CmsDeliveryResolutionKind Kind { get; init; }
    public int StatusCode { get; init; } = 200;
    public string Path { get; init; } = "/";
    public string Culture { get; init; } = string.Empty;
    public string? Slug { get; init; }
    public string? Delegate { get; init; }
    public bool IsTerminal { get; init; }

    /// <summary><c>/cms/share/{token}</c>. <see cref="Slug"/> is the token, not a page slug.</summary>
    public bool IsSharePreview { get; init; }

    /// <summary>The route culture is a built-in language that the site's EnabledCultures list does not name.</summary>
    public bool CultureMissingFromSite { get; init; }
}

public sealed class CmsDeliveryResolveFacts
{
    public string? Host { get; init; }
    public Guid? TenantId { get; init; }
    public IReadOnlyList<string> PublicHosts { get; init; } = Array.Empty<string>();
    public PublicRedirectRuleDto? Redirect { get; init; }
    public CmsPublishedPageDto? Content { get; init; }
    public CmsDeliveryListingDto? Listing { get; init; }
}

/// <summary>Classifies a public path. It does not read storage and it does not redirect the console.</summary>
public static class CmsDeliveryResolver
{
    public static string NormalizePath(string? path)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            return "/";
        }

        var value = path.Trim();
        if (Uri.TryCreate(value, UriKind.Absolute, out var absolute) && !value.StartsWith("/", StringComparison.Ordinal))
        {
            value = absolute.AbsolutePath;
        }

        var query = value.IndexOfAny(['?', '#']);
        if (query >= 0)
        {
            value = value[..query];
        }

        if (!value.StartsWith('/'))
        {
            value = "/" + value;
        }

        if (value.Length > 1)
        {
            value = value.TrimEnd('/');
        }

        return value.Length == 0 ? "/" : value;
    }

    /// <summary>Same reserved prefixes as the console redirect middleware, so this API agrees with it.</summary>
    public static bool AllowsRedirect(string? path)
    {
        var normalized = NormalizePath(path);
        if (normalized.Equals("/robots.txt", StringComparison.OrdinalIgnoreCase)
            || normalized.Equals("/sitemap.xml", StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        return !normalized.StartsWith("/api/", StringComparison.OrdinalIgnoreCase)
            && !normalized.StartsWith("/cms/", StringComparison.OrdinalIgnoreCase)
            && !normalized.StartsWith("/panel", StringComparison.OrdinalIgnoreCase)
            && !normalized.StartsWith("/account", StringComparison.OrdinalIgnoreCase)
            && !normalized.StartsWith("/swagger", StringComparison.OrdinalIgnoreCase)
            && !normalized.StartsWith("/_framework", StringComparison.OrdinalIgnoreCase)
            && !normalized.StartsWith("/_content", StringComparison.OrdinalIgnoreCase)
            && !normalized.StartsWith("/_blazor", StringComparison.OrdinalIgnoreCase);
    }

    public static CmsDeliveryRoutePlan Plan(
        string? path,
        string? cultureQuery,
        string? defaultCulture,
        IReadOnlyCollection<string>? enabledCultures)
    {
        var normalized = NormalizePath(path);
        var fallbackCulture = string.IsNullOrWhiteSpace(defaultCulture) ? "en" : defaultCulture.Trim();
        var enabled = enabledCultures ?? Array.Empty<string>();

        if (IsZone(normalized, "/kb"))
        {
            return Terminal(CmsDeliveryResolutionKind.NotCms, 404, normalized, fallbackCulture, CmsDeliveryDelegates.KnowledgeBase);
        }

        if (IsZone(normalized, "/panel") || IsZone(normalized, "/account") || IsZone(normalized, "/connect"))
        {
            return Terminal(CmsDeliveryResolutionKind.NotCms, 404, normalized, fallbackCulture, CmsDeliveryDelegates.Console);
        }

        if (!CMSRouteMatcher.TryMatch(normalized, out var route))
        {
            return Terminal(CmsDeliveryResolutionKind.NotCms, 404, normalized, fallbackCulture, null);
        }

        if (route.Kind == CmsRouteKind.Share)
        {
            // The public host renders the draft. Sending /cms/share to the console 404s for an anonymous visitor.
            return new CmsDeliveryRoutePlan
            {
                Kind = CmsDeliveryResolutionKind.Page,
                StatusCode = 200,
                Path = normalized,
                Culture = fallbackCulture,
                Slug = route.Slug,
                IsSharePreview = true
            };
        }

        // /cms/preview/{id} is a PublicHost route. Sending that same path to the console 404s:
        // PanelHost serves /panel/cms/preview/{id}. PublicSite signs the visitor in and then
        // continues to the panel route, so delivery must not 301 the public path.
        if (route.Kind == CmsRouteKind.Preview)
        {
            return Terminal(CmsDeliveryResolutionKind.NotCms, 404, normalized, fallbackCulture, null);
        }

        if (!TryResolveCulture(route.Culture, cultureQuery, fallbackCulture, enabled, out var culture, out var cultureMissingFromSite))
        {
            return Terminal(CmsDeliveryResolutionKind.NotFound, 404, normalized, fallbackCulture, null);
        }

        if (route.Kind == CmsRouteKind.NotFound)
        {
            return Terminal(CmsDeliveryResolutionKind.NotFound, 404, normalized, culture, null);
        }

        return new CmsDeliveryRoutePlan
        {
            Kind = route.Kind switch
            {
                CmsRouteKind.Post => CmsDeliveryResolutionKind.Post,
                CmsRouteKind.BlogIndex => CmsDeliveryResolutionKind.BlogArchive,
                CmsRouteKind.Category => CmsDeliveryResolutionKind.Category,
                CmsRouteKind.Search => CmsDeliveryResolutionKind.Search,
                _ => CmsDeliveryResolutionKind.Page
            },
            Path = normalized,
            Culture = culture,
            Slug = route.Kind == CmsRouteKind.Home ? CMSConsts.HomeSlug : route.Slug,
            StatusCode = 200,
            CultureMissingFromSite = cultureMissingFromSite
        };
    }

    public static CmsDeliveryResolutionDto Complete(CmsDeliveryRoutePlan plan, CmsDeliveryResolveFacts facts)
    {
        var culture = string.IsNullOrEmpty(plan.Culture) ? "en" : plan.Culture;
        var resolution = new CmsDeliveryResolutionDto
        {
            Kind = plan.Kind,
            StatusCode = plan.StatusCode,
            Path = plan.Path,
            Culture = culture,
            IsRightToLeft = SiteSettings.IsRightToLeft(culture),
            RequestedHost = CmsPublicHosts.Normalize(facts.Host),
            TenantId = facts.TenantId,
            UsesHostTenant = true,
            PublicHostMatched = CmsPublicHosts.Matches(facts.Host, facts.PublicHosts),
            Delegate = plan.Delegate
        };

        if (facts.Redirect != null && AllowsRedirect(plan.Path))
        {
            var gone = facts.Redirect.Type == RedirectType.Gone;
            resolution.Kind = gone ? CmsDeliveryResolutionKind.Gone : CmsDeliveryResolutionKind.Redirect;
            resolution.StatusCode = (int)facts.Redirect.Type;
            resolution.Redirect = facts.Redirect;
            resolution.Delegate = null;
            resolution.Page = null;
            resolution.Listing = null;
            resolution.IsBuiltIn = false;
            return resolution;
        }

        if (plan.IsTerminal)
        {
            return resolution;
        }

        resolution.Page = facts.Content;
        if (plan.Kind == CmsDeliveryResolutionKind.Search && resolution.Page != null)
        {
            resolution.Page.NoIndex = true;
        }

        resolution.Listing = facts.Listing;
        if (plan.Kind is CmsDeliveryResolutionKind.Page or CmsDeliveryResolutionKind.Post)
        {
            if (facts.Content == null)
            {
                resolution.Kind = CmsDeliveryResolutionKind.NotFound;
                resolution.StatusCode = 404;
                return resolution;
            }

            resolution.Kind = facts.Content.Kind == PageKind.Post
                ? CmsDeliveryResolutionKind.Post
                : CmsDeliveryResolutionKind.Page;
            resolution.StatusCode = 200;
            resolution.IsRightToLeft = facts.Content.IsRightToLeft;
            resolution.Culture = string.IsNullOrEmpty(facts.Content.Culture) ? culture : facts.Content.Culture;
            return resolution;
        }

        resolution.IsBuiltIn = facts.Content == null;
        if (facts.Content != null)
        {
            resolution.IsRightToLeft = facts.Content.IsRightToLeft;
        }

        resolution.StatusCode = 200;
        return resolution;
    }

    public static readonly string[] BuiltInCultures = CmsRouteCulture.BuiltInCultures;

    public static bool TryResolveCulture(
        string? routeCulture,
        string? queryCulture,
        string defaultCulture,
        IReadOnlyCollection<string> enabled,
        out string culture,
        out bool cultureMissingFromSite)
    {
        cultureMissingFromSite = false;
        if (!string.IsNullOrWhiteSpace(routeCulture))
        {
            var match = Match(enabled, routeCulture);
            if (match != null)
            {
                culture = match;
                return true;
            }

            // Stage often still has the column default "en". A built-in prefix must still look up the page.
            var builtIn = Match(BuiltInCultures, routeCulture);
            if (builtIn == null)
            {
                culture = defaultCulture;
                return false;
            }

            culture = builtIn;
            cultureMissingFromSite = true;
            return true;
        }

        // An unprefixed URL is the site default culture. A culture query, cookie, or Accept-Language
        // must not serve a different language at that same URL (sufi-chain#943).
        _ = queryCulture;
        culture = Match(enabled, defaultCulture) ?? defaultCulture;
        if (Match(enabled, defaultCulture) == null && Match(BuiltInCultures, culture) != null)
        {
            cultureMissingFromSite = enabled.Count == 0 || Match(enabled, culture) == null;
        }

        return true;
    }

    private static CmsDeliveryRoutePlan Terminal(
        CmsDeliveryResolutionKind kind,
        int statusCode,
        string path,
        string culture,
        string? @delegate) =>
        new()
        {
            Kind = kind,
            StatusCode = statusCode,
            Path = path,
            Culture = culture,
            Delegate = @delegate,
            IsTerminal = true
        };

    private static string? Match(IReadOnlyCollection<string> enabled, string? name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return null;
        }

        return enabled.FirstOrDefault(culture => string.Equals(culture, name.Trim(), StringComparison.OrdinalIgnoreCase));
    }

    private static bool IsZone(string path, string prefix) =>
        path.Equals(prefix, StringComparison.OrdinalIgnoreCase)
        || path.StartsWith(prefix + "/", StringComparison.OrdinalIgnoreCase);
}
