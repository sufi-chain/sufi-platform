using System.Globalization;
using System.Xml.Linq;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using SufiChain.SufiPlatform.SufiCMS.Delivery;
using SufiChain.SufiPlatform.SufiCMS.Http;

namespace SufiChain.SufiPlatform.SufiCMS.Seo;

/// <summary>Serves <c>/robots.txt</c>, <c>/sitemap.xml</c> and the per-culture <c>/blog/rss.xml</c> feeds.</summary>
public class CMSSeoEndpointMiddleware
{
    public const string RssPath = "/blog/rss.xml";
    public const int RssItemCount = 30;

    private static readonly XNamespace SitemapNs = "http://www.sitemaps.org/schemas/sitemap/0.9";
    private static readonly XNamespace XhtmlNs = "http://www.w3.org/1999/xhtml";
    private static readonly XNamespace AtomNs = "http://www.w3.org/2005/Atom";

    private readonly RequestDelegate _next;

    public CMSSeoEndpointMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public virtual async Task InvokeAsync(HttpContext context, IPublicSeoAppService publicSeoAppService, IPublicCmsAppService publicCmsAppService)
    {
        if (!HttpMethods.IsGet(context.Request.Method) && !HttpMethods.IsHead(context.Request.Method))
        {
            await _next(context);
            return;
        }

        var isRobots = IsPath(context, "/robots.txt");
        var isSitemap = IsPath(context, "/sitemap.xml");
        var rssCulture = TryGetRssCulture(context.Request.Path.Value, out var culture) ? culture : null;
        var isRss = rssCulture != null;
        if (!isRobots && !isSitemap && !isRss)
        {
            await _next(context);
            return;
        }

        var (resolved, scope) = await CmsHttpTenant.TryBeginAsync(context);
        if (!resolved)
        {
            await _next(context);
            return;
        }

        using (scope)
        {
            if (isRobots)
            {
                var robots = await publicSeoAppService.GetRobotsAsync();
                context.Response.ContentType = "text/plain; charset=utf-8";
                await context.Response.WriteAsync(RobotsBody(context, robots.Body));
                return;
            }

            if (isSitemap)
            {
                var sitemap = await publicSeoAppService.GetSitemapAsync();
                context.Response.ContentType = "application/xml; charset=utf-8";
                await context.Response.WriteAsync(BuildSitemapXml(context, sitemap));
                return;
            }

            var site = await publicCmsAppService.GetSiteAsync();
            var feedCulture = rssCulture!.Length == 0 ? site.DefaultCulture : rssCulture;
            var enabled = site.Cultures.FirstOrDefault(c => string.Equals(c.Name, feedCulture, StringComparison.OrdinalIgnoreCase));
            if (enabled == null || (rssCulture.Length > 0 && string.Equals(enabled.Name, site.DefaultCulture, StringComparison.OrdinalIgnoreCase)))
            {
                await _next(context);
                return;
            }

            var posts = await publicCmsAppService.GetPostsAsync(new GetPublishedPostsInput
            {
                Culture = enabled.Name,
                MaxResultCount = RssItemCount
            });

            context.Response.ContentType = "application/rss+xml; charset=utf-8";
            context.Response.Headers.CacheControl = "public, max-age=300";
            await context.Response.WriteAsync(BuildRssXml(context, site, enabled.Name, posts.Items));
        }
    }

    /// <summary>Matches <c>/blog/rss.xml</c> (empty culture = default) and <c>/{culture}/blog/rss.xml</c>.</summary>
    public static bool TryGetRssCulture(string? path, out string culture)
    {
        culture = string.Empty;
        if (string.IsNullOrEmpty(path))
        {
            return false;
        }

        if (path.Equals(RssPath, StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        if (!path.EndsWith(RssPath, StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        var prefix = path[..^RssPath.Length].Trim('/');
        if (prefix.Length is < 2 or > 20 || prefix.Contains('/'))
        {
            return false;
        }

        culture = prefix;
        return true;
    }

    protected virtual bool IsPath(HttpContext context, string path)
    {
        return context.Request.Path.Equals(path, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// On a cutover console host, public paths stay allowed and the sitemap line points at the public origin.
    /// The later <c>Disallow: /</c> phase is not applied.
    /// </summary>
    protected virtual string RobotsBody(HttpContext context, string body)
    {
        var sitemap = ToAbsoluteUrl(context, "/sitemap.xml");
        var options = context.RequestServices.GetService<IOptions<CmsPublicCutoverOptions>>()?.Value;
        if (options == null || !CmsPublicCutover.TryGetSite(options, context.Request.Host.Host, out var site))
        {
            return CmsRobotsDocument.Apply(body, sitemap, disallowSearch: true);
        }

        var allowed = CmsPublicCutoverRobots.Select(body);
        return CmsPublicCutoverRobots.PointSitemapAt(
            CmsRobotsDocument.Apply(allowed, sitemap, disallowSearch: false),
            site.PublicOrigin);
    }

    protected virtual string BuildSitemapXml(HttpContext context, IReadOnlyCollection<SitemapUrlDto> urls)
    {
        var now = DateTime.UtcNow;
        var listed = urls.Where(url => CmsSitemapInclusion.Include(url.Location, url.NoIndex, url.ExpiresAt, now, redirectPaths: null));
        var urlSet = new XElement(SitemapNs + "urlset",
            new XAttribute(XNamespace.Xmlns + "xhtml", XhtmlNs),
            listed.Select(url => new XElement(SitemapNs + "url",
                new XElement(SitemapNs + "loc", ToAbsoluteUrl(context, url.Location)),
                url.LastModified.HasValue ? new XElement(SitemapNs + "lastmod", url.LastModified.Value.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)) : null,
                new XElement(SitemapNs + "changefreq", url.ChangeFrequency),
                new XElement(SitemapNs + "priority", url.Priority.ToString("0.0", CultureInfo.InvariantCulture)),
                url.Alternates.Select(alternate => new XElement(XhtmlNs + "link",
                    new XAttribute("rel", "alternate"),
                    new XAttribute("hreflang", alternate.Culture),
                    new XAttribute("href", ToAbsoluteUrl(context, alternate.Location)))))));

        return Serialize(urlSet);
    }

    protected virtual string BuildRssXml(HttpContext context, CmsSiteDto site, string culture, IReadOnlyList<CmsPostSummaryDto> posts)
    {
        var blogUrl = ToAbsoluteUrl(context, CmsUrls.Localize(CmsUrls.BlogPath, culture, site.DefaultCulture));
        var feedUrl = ToAbsoluteUrl(context, CmsUrls.Localize(RssPath, culture, site.DefaultCulture));
        var channel = new XElement("channel",
            new XElement("title", string.IsNullOrWhiteSpace(site.Identity.Name) ? context.Request.Host.Host : site.Identity.Name),
            new XElement("link", blogUrl),
            new XElement("description", site.Identity.Name),
            new XElement("language", culture),
            new XElement(AtomNs + "link",
                new XAttribute("href", feedUrl),
                new XAttribute("rel", "self"),
                new XAttribute("type", "application/rss+xml")),
            posts.FirstOrDefault()?.PublishedAt is { } latest ? new XElement("lastBuildDate", ToRfc822(latest)) : null,
            posts.Select(post => new XElement("item",
                new XElement("title", post.Title),
                new XElement("link", ToAbsoluteUrl(context, post.Url)),
                new XElement("guid", new XAttribute("isPermaLink", "false"), post.Id.ToString("D")),
                string.IsNullOrWhiteSpace(post.Excerpt) ? null : new XElement("description", post.Excerpt),
                post.PublishedAt.HasValue ? new XElement("pubDate", ToRfc822(post.PublishedAt.Value)) : null,
                post.Tags.Select(tag => new XElement("category", tag)))));

        return Serialize(new XElement("rss",
            new XAttribute("version", "2.0"),
            new XAttribute(XNamespace.Xmlns + "atom", AtomNs),
            channel));
    }

    protected virtual string ToAbsoluteUrl(HttpContext context, string location)
    {
        if (location.StartsWith("http://", StringComparison.OrdinalIgnoreCase)
            || location.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
        {
            return location;
        }

        var path = location.StartsWith("/", StringComparison.Ordinal) ? location : "/" + location;
        return $"{context.Request.Scheme}://{context.Request.Host}{path}";
    }

    private static string ToRfc822(DateTime value) =>
        DateTime.SpecifyKind(value, value.Kind == DateTimeKind.Unspecified ? DateTimeKind.Utc : value.Kind)
            .ToUniversalTime()
            .ToString("r", CultureInfo.InvariantCulture);

    private static string Serialize(XElement root)
    {
        return "<?xml version=\"1.0\" encoding=\"utf-8\"?>" + root.ToString(SaveOptions.DisableFormatting);
    }
}
