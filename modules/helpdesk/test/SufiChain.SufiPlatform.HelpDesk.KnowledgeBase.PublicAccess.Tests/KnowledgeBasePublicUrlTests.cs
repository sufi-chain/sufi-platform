using System.Reflection;
using Microsoft.Extensions.Configuration;
using NSubstitute;
using Shouldly;
using SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.Articles;
using SufiChain.SufiPlatform.Tenants;
using Volo.Abp.MultiTenancy;
using Xunit;

namespace SufiChain.SufiPlatform.HelpDesk.KnowledgeBase;

public class KnowledgeBasePublicUrlTests
{
    private static readonly Guid TenantId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");

    [Fact]
    public void Host_without_a_custom_domain_uses_the_public_host()
    {
        KnowledgeBasePublicBaseUrl.Resolve("https://public.example", null, null)
            .ShouldBe("https://public.example");
        KnowledgeBasePublicBaseUrl.Article("https://public.example/", "guide", "fa", "tickets")
            .ShouldBe("https://public.example/kb/guide/fa/articles/tickets");
    }

    [Fact]
    public void Missing_public_host_uses_the_openiddict_public_root()
    {
        KnowledgeBasePublicBaseUrl.Resolve(null, "https://public.example/signin-oidc", null)
            .ShouldBe("https://public.example");
    }

    [Fact]
    public void Verified_custom_domain_keeps_the_public_host_scheme_and_port()
    {
        KnowledgeBasePublicBaseUrl.Resolve("http://public.offline.test:18082", null, "shop.example")
            .ShouldBe("http://shop.example:18082");
        KnowledgeBasePublicBaseUrl.Resolve("https://public.example", null, "shop.example")
            .ShouldBe("https://shop.example");
    }

    [Fact]
    public void Unsafe_hosts_are_not_emitted()
    {
        KnowledgeBasePublicBaseUrl.Resolve("https://*.example", null, null).ShouldBeNull();
        KnowledgeBasePublicBaseUrl.Resolve("https://public.example", null, "https://evil.example;frame").ShouldBe("https://public.example");
        KnowledgeBasePublicBaseUrl.Article("https://public.example", "guide", "fa", "bad slug").ShouldBeNull();
    }

    [Fact]
    public async Task Resolver_prefers_a_verified_custom_domain_over_a_generated_host()
    {
        var tenant = Tenant();
        tenant.Domains.Add(Domain("acme.platform.test", TenantDomainType.Generated, verified: true, active: true));
        tenant.Domains.Add(Domain("shop.example", TenantDomainType.Custom, verified: true, active: true));
        tenant.Domains.Add(Domain("pending.example", TenantDomainType.Custom, verified: false, active: false));

        var origin = await Resolve(tenant, "https://public.example");

        origin.ShouldBe("https://shop.example");
    }

    [Fact]
    public async Task Resolver_for_the_host_uses_the_configured_public_host()
    {
        var origin = await Resolve(tenant: null, "https://public.offline.test:18443");

        origin.ShouldBe("https://public.offline.test:18443");
        KnowledgeBasePublicBaseUrl.Article(origin, "guide", "fa", "tickets")
            .ShouldBe("https://public.offline.test:18443/kb/guide/fa/articles/tickets");
    }

    [Fact]
    public void Console_article_link_does_not_use_the_console_origin()
    {
        var source = File.ReadAllText(FindRepoFile(
            "modules/helpdesk/src/SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.Blazor/Pages/Articles/ArticleEditor.PublicVisibility.cs"));
        source.ShouldContain("KnowledgeBasePublicBaseUrl.Article");
        source.ShouldNotContain("ToAbsoluteUri");
    }

    private static async Task<string?> Resolve(Tenant? tenant, string publicHost)
    {
        var current = Substitute.For<ICurrentTenant>();
        current.Id.Returns(tenant?.Id);
        var tenants = Substitute.For<ITenantRepository>();
        tenants.FindAsync(TenantId, true, Arg.Any<CancellationToken>()).Returns(tenant);
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                [KnowledgeBasePublicBaseUrl.PublicHostUrlKey] = publicHost
            })
            .Build();
        var resolver = new KnowledgeBasePublicUrlResolver(current, tenants, configuration);
        return await resolver.ResolveBaseAsync();
    }

    private static Tenant Tenant() =>
        (Tenant)Activator.CreateInstance(
            typeof(Tenant),
            BindingFlags.Instance | BindingFlags.NonPublic,
            binder: null,
            args: [TenantId, "Acme", "ACME"],
            culture: null)!;

    private static TenantDomain Domain(string host, TenantDomainType type, bool verified, bool active) =>
        (TenantDomain)Activator.CreateInstance(
            typeof(TenantDomain),
            BindingFlags.Instance | BindingFlags.NonPublic,
            binder: null,
            args: [Guid.NewGuid(), TenantId, host, type, verified, active],
            culture: null)!;

    private static string FindRepoFile(string relativePath)
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null)
        {
            var candidate = Path.Combine(dir.FullName, relativePath);
            if (File.Exists(candidate))
            {
                return candidate;
            }

            dir = dir.Parent;
        }

        throw new FileNotFoundException(relativePath);
    }
}
