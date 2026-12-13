using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Shouldly;
using SufiChain.SufiPlatform.SufiCMS.Seo;
using Xunit;

namespace SufiChain.SufiPlatform.SufiCMS;

public class CmsPublicCutoverTests
{
    [Fact]
    public void Disabled_cutover_leaves_the_console_rendering_the_page()
    {
        new CmsPublicCutoverOptions().Enabled.ShouldBeFalse();
        var options = Options(enabled: false);
        CmsPublicCutover.TryRedirect(options, "console.sufichain.com", "/p/about", "x=1", null, out _).ShouldBeFalse();
        CmsPublicCutover.TryRedirectToOrigin(options, "https://sufichain.com", "/p/about", "x=1", null, out _).ShouldBeFalse();
    }

    [Fact]
    public void Public_paths_redirect_once_and_excluded_paths_stay()
    {
        var options = Options(enabled: true);
        Redirect(options, "/").ShouldBe("https://sufichain.com/");
        Redirect(options, "/fa").ShouldBe("https://sufichain.com/fa");
        Redirect(options, "/p/about", "x=1").ShouldBe("https://sufichain.com/p/about?x=1");
        Redirect(options, "/blog/hello").ShouldBe("https://sufichain.com/blog/hello");
        Redirect(options, "/blog/rss.xml").ShouldBe("https://sufichain.com/blog/rss.xml");
        Redirect(options, "/fa/category/news").ShouldBe("https://sufichain.com/fa/category/news");
        Redirect(options, "/search", "q=chain").ShouldBe("https://sufichain.com/search?q=chain");
        Redirect(options, "/sitemap.xml").ShouldBe("https://sufichain.com/sitemap.xml");

        CmsPublicCutover.TryRedirect(options, "console.sufichain.com", "/panel/admin", null, null, out _).ShouldBeFalse();
        CmsPublicCutover.TryRedirect(options, "console.sufichain.com", "/api/cms", null, null, out _).ShouldBeFalse();
        CmsPublicCutover.TryRedirect(options, "console.sufichain.com", "/connect/authorize", null, null, out _).ShouldBeFalse();
        CmsPublicCutover.TryRedirect(options, "console.sufichain.com", "/account/login", null, null, out _).ShouldBeFalse();
        CmsPublicCutover.TryRedirect(options, "console.sufichain.com", "/kb/guide", null, null, out _).ShouldBeFalse();
        CmsPublicCutover.TryRedirect(options, "console.sufichain.com", "/cms/preview/11111111-1111-1111-1111-111111111111", null, null, out _).ShouldBeFalse();
        CmsPublicCutover.TryRedirect(options, "console.sufichain.com", "/cms/share/token", null, null, out _).ShouldBeFalse();
        CmsPublicCutover.TryRedirect(options, "console.sufichain.com", "/robots.txt", null, null, out _).ShouldBeFalse();
        CmsPublicCutover.TryRedirect(options, "tenant.sufichain.com", "/p/about", null, null, out _).ShouldBeFalse();
    }

    [Fact]
    public void Renamed_paths_resolve_to_the_final_public_url_in_one_hop()
    {
        CmsPublicCutoverOptions.MinimumRetentionDays.ShouldBeGreaterThanOrEqualTo(365);
        var options = Options(enabled: true);
        options.RenamedPaths.Add(new CmsPublicCutoverRename { From = "/old-landing", To = "/mid" });
        var rules = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["/mid"] = "/p/new",
            ["/p/new"] = "https://evil.example/phish",
            ["/legacy"] = "https://sufichain.com/blog/hello"
        };

        var location = Redirect(options, "/old-landing", "q=1", rules);
        location.ShouldBe("https://sufichain.com/p/new?q=1");
        location.ShouldNotContain("console.sufichain.com");
        location.ShouldNotContain("evil.example");
        Redirect(options, "/legacy", rules: rules).ShouldBe("https://sufichain.com/blog/hello");

        options.RenamedPaths.Clear();
        options.RenamedPaths.Add(new CmsPublicCutoverRename { From = "/retired", To = "/panel/admin" });
        CmsPublicCutover.TryRedirect(options, "console.sufichain.com", "/retired", null, null, out _).ShouldBeFalse();
    }

    [Fact]
    public void Stage_console_uses_its_own_public_origin()
    {
        var options = Options(enabled: true);
        CmsPublicCutover.TryRedirect(options, "stage.console.sufichain.com", "/p/about", null, null, out var location).ShouldBeTrue();
        location.ShouldBe("https://stage.sufichain.com/p/about");
    }

    [Fact]
    public void Default_provider_reads_configured_sites_and_ignores_the_switch()
    {
        var provider = new CmsPublicCutoverSiteOriginProvider(Microsoft.Extensions.Options.Options.Create(Options(enabled: false)));
        Origin(provider, "console.sufichain.com").ShouldBe("https://sufichain.com");
        Origin(provider, "stage.console.sufichain.com").ShouldBe("https://stage.sufichain.com");
        Origin(provider, "tenant.sufichain.com").ShouldBeNull();
        Origin(provider, "").ShouldBeNull();
    }

    [Fact]
    public async Task Middleware_uses_the_provider_and_stays_off_by_default()
    {
        var provider = new FixedOriginProvider("https://pages.example");
        var disabled = await InvokeAsync(Options(enabled: false), provider, "tenant.sufichain.com", "/p/about", "x=1");
        disabled.StatusCode.ShouldBe(StatusCodes.Status200OK);
        disabled.NextCalled.ShouldBeTrue();
        disabled.Location.ShouldBeNull();
        provider.Calls.ShouldBe(0);

        var enabled = await InvokeAsync(Options(enabled: true), provider, "tenant.sufichain.com", "/p/about", "x=1");
        enabled.StatusCode.ShouldBe(StatusCodes.Status301MovedPermanently);
        enabled.NextCalled.ShouldBeFalse();
        enabled.Location.ShouldBe("https://pages.example/p/about?x=1");
        provider.Calls.ShouldBe(1);

        var missing = await InvokeAsync(Options(enabled: true), new FixedOriginProvider(null), "console.sufichain.com", "/p/about", null);
        missing.StatusCode.ShouldBe(StatusCodes.Status200OK);
        missing.NextCalled.ShouldBeTrue();
    }

    [Fact]
    public async Task Middleware_keeps_excluded_paths_and_does_not_chain_renames()
    {
        var provider = new FixedOriginProvider("https://pages.example");
        var options = Options(enabled: true);
        foreach (var path in new[]
        {
            "/panel/admin",
            "/api/cms",
            "/connect/authorize",
            "/account/login",
            "/kb/guide",
            "/cms/preview/11111111-1111-1111-1111-111111111111",
            "/cms/share/token",
            "/robots.txt"
        })
        {
            var stayed = await InvokeAsync(options, provider, "tenant.sufichain.com", path, null);
            stayed.StatusCode.ShouldBe(StatusCodes.Status200OK);
            stayed.NextCalled.ShouldBeTrue();
            stayed.Location.ShouldBeNull();
        }

        options.RenamedPaths.Add(new CmsPublicCutoverRename { From = "/old-landing", To = "/mid" });
        options.RenamedPaths.Add(new CmsPublicCutoverRename { From = "/mid", To = "/p/new" });
        options.RenamedPaths.Add(new CmsPublicCutoverRename { From = "/p/new", To = "https://evil.example/phish" });
        var once = await InvokeAsync(options, provider, "tenant.sufichain.com", "/old-landing", "q=1");
        once.StatusCode.ShouldBe(StatusCodes.Status301MovedPermanently);
        once.NextCalled.ShouldBeFalse();
        var location = once.Location ?? "";
        location.ShouldBe("https://pages.example/p/new?q=1");
        location.ShouldNotContain("evil.example");
        location.ShouldNotContain("/mid");
        location.ShouldNotContain("/old-landing");
    }

    [Fact]
    public void Go_live_robots_keep_public_paths_allowed_and_do_not_apply_phase_3()
    {
        CmsPublicCutoverRobots.Phase3Active.ShouldBeFalse();
        var stored = "User-agent: *\nAllow: /\n";
        CmsPublicCutoverRobots.Select(stored).ShouldBe(stored);

        var blocked = CmsPublicCutoverRobots.Select("User-agent: *\nDisallow: /\nDisallow: /panel\n");
        blocked.ShouldContain("Allow: /");
        blocked.ShouldContain("Allow: /p/");
        blocked.ShouldContain("Allow: /blog");
        blocked.ShouldContain("Allow: /category/");
        blocked.ShouldContain("Allow: /search");
        blocked.ShouldContain("Allow: /sitemap.xml");
        blocked.ShouldContain("Disallow: /panel");
        Lines(blocked).ShouldNotContain("Disallow: /");
        CmsPublicCutoverRobots.Select(CmsPublicCutoverRobots.Phase3Body).ShouldNotBe(CmsPublicCutoverRobots.Phase3Body);

        var pointed = CmsPublicCutoverRobots.PointSitemapAt("Sitemap: https://console.sufichain.com/sitemap.xml\n", "https://sufichain.com");
        pointed.ShouldContain("Sitemap: https://sufichain.com/sitemap.xml");
        pointed.ShouldNotContain("console.sufichain.com");
    }

    private static string Redirect(CmsPublicCutoverOptions options, string path, string? query = null, IReadOnlyDictionary<string, string>? rules = null)
    {
        CmsPublicCutover.TryRedirect(options, "console.sufichain.com", path, query, rules, out var location).ShouldBeTrue();
        return location;
    }

    private static CmsPublicCutoverOptions Options(bool enabled) => new()
    {
        Enabled = enabled,
        Sites =
        [
            new CmsPublicCutoverSite { ConsoleHost = "console.sufichain.com", PublicOrigin = "https://sufichain.com" },
            new CmsPublicCutoverSite { ConsoleHost = "stage.console.sufichain.com", PublicOrigin = "https://stage.sufichain.com" }
        ]
    };

    private static List<string> Lines(string body) =>
        body.Split('\n', StringSplitOptions.RemoveEmptyEntries).Select(line => line.Trim()).ToList();

    private static string? Origin(ICmsPublicOriginProvider provider, string host)
    {
        var context = new DefaultHttpContext();
        context.Request.Host = new HostString(host);
        return provider.GetPublicOrigin(context);
    }

    private static async Task<CutoverResult> InvokeAsync(
        CmsPublicCutoverOptions options,
        ICmsPublicOriginProvider provider,
        string host,
        string path,
        string? query)
    {
        var nextCalled = false;
        var context = new DefaultHttpContext();
        context.RequestServices = new ServiceCollection().BuildServiceProvider();
        context.Request.Method = HttpMethods.Get;
        context.Request.Host = new HostString(host);
        context.Request.Path = path;
        if (!string.IsNullOrEmpty(query))
        {
            context.Request.QueryString = new QueryString(query.StartsWith('?') ? query : "?" + query);
        }

        var middleware = new CmsPublicCutoverMiddleware(inner =>
        {
            nextCalled = true;
            inner.Response.StatusCode = StatusCodes.Status200OK;
            return Task.CompletedTask;
        });
        await middleware.InvokeAsync(context, Microsoft.Extensions.Options.Options.Create(options), provider);
        var location = context.Response.Headers.Location.ToString();
        return new CutoverResult(context.Response.StatusCode, nextCalled, string.IsNullOrEmpty(location) ? null : location);
    }

    private sealed record CutoverResult(int StatusCode, bool NextCalled, string? Location);

    private sealed class FixedOriginProvider : ICmsPublicOriginProvider
    {
        private readonly string? _origin;

        public FixedOriginProvider(string? origin) => _origin = origin;

        public int Calls { get; private set; }

        public string? GetPublicOrigin(HttpContext context)
        {
            Calls++;
            return _origin;
        }
    }
}
