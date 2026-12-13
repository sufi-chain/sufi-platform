using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using NSubstitute;
using Shouldly;
using SufiChain.SufiPlatform.Menus.Menus;
using SufiChain.SufiPlatform.SufiCMS.Delivery;
using SufiChain.SufiPlatform.SufiCMS.Localization;
using SufiChain.SufiPlatform.SufiCMS.Pages;
using SufiChain.SufiPlatform.SufiCMS.Seo;
using SufiChain.SufiPlatform.SufiCMS.Settings;
using SufiChain.SufiPlatform.SufiCMS.Site;
using SufiChain.SufiPlatform.Tenants;
using Volo.Abp.Caching;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Domain.Entities.Events;
using Volo.Abp.EventBus.Distributed;
using Volo.Abp.Guids;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Settings;
using Xunit;

namespace SufiChain.SufiPlatform.SufiCMS;

public class CmsPublicHostGateTests
{
    private static readonly Guid DemoId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
    private static readonly Guid ArianId = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb");

    [Fact]
    public async Task Separate_database_domain_resolves_to_the_tenant_without_a_host_cms_row()
    {
        var ambient = new AmbientTenant();
        var demo = Tenant(DemoId, "Demo");
        demo.UpsertVerifiedCustomDomain(Guid.NewGuid(), "demo.example");
        var arian = Tenant(ArianId, "Acme", "Server=acme-db");
        arian.UpsertVerifiedCustomDomain(Guid.NewGuid(), "acme.example");
        var store = Store(ambient, demo, arian);
        var gate = Gate(ambient, store);

        (await store.FindTenantNameByHostAsync("demo.example")).ShouldBe("Demo");
        (await store.FindTenantNameByHostAsync("acme.example")).ShouldBe("Acme");
        using (var demoHold = await gate.OpenAsync("demo.example"))
        {
            demoHold.Reject.ShouldBeFalse();
            demoHold.Decision.Kind.ShouldBe(CmsPublicHostDecisionKind.Tenant);
            demoHold.Decision.TenantId.ShouldBe(DemoId);
        }

        using (var hold = await gate.OpenAsync("acme.example:443"))
        {
            hold.Reject.ShouldBeFalse();
            hold.Decision.Kind.ShouldBe(CmsPublicHostDecisionKind.Tenant);
            hold.Decision.TenantId.ShouldBe(ArianId);
        }

        using var panel = await gate.OpenAsync("app.demo.example");
        panel.Reject.ShouldBeTrue();
        panel.Decision.Kind.ShouldBe(CmsPublicHostDecisionKind.Unknown);
    }

    [Fact]
    public async Task Open_switches_to_the_tenant_before_the_site_is_read()
    {
        var ambient = new AmbientTenant();
        var domains = Substitute.For<ITenantDomainStore>();
        domains.ListPublicHostsAsync().Returns(
        [
            new TenantPublicHost
            {
                TenantId = ArianId,
                Name = "Acme",
                NormalizedName = "ARIAN",
                CustomHosts = ["acme.example"]
            }
        ]);
        var gate = Gate(ambient, domains);

        using (var hold = await gate.OpenAsync("acme.example"))
        {
            using (hold.Activate(ambient))
            {
                hold.Decision.TenantId.ShouldBe(ArianId);
                await Task.Yield();
                ambient.Id.ShouldBe(ArianId);
                Page(ambient).ShouldBe("acme-home");
            }
        }

        ambient.Id.ShouldBeNull();
        Page(ambient).ShouldBe("sufi-marketing");
    }

    [Fact]
    public async Task Unverified_custom_domain_does_not_resolve()
    {
        var ambient = new AmbientTenant();
        var arian = Tenant(ArianId, "Acme", "Server=acme-db");
        arian.UpsertVerifiedCustomDomain(Guid.NewGuid(), "acme.example");
        arian.Domains.Single(domain => domain.Host == "acme.example").SetStatus(false, false);
        var gate = Gate(ambient, Store(ambient, arian));

        using var hold = await gate.OpenAsync("acme.example");

        hold.Reject.ShouldBeTrue();
        hold.Decision.Kind.ShouldBe(CmsPublicHostDecisionKind.Unknown);
        ambient.Id.ShouldBeNull();
        Page(ambient).ShouldBe("sufi-marketing");
    }

    [Fact]
    public async Task Verified_custom_domain_resolves_to_the_tenant_home_page()
    {
        var ambient = new AmbientTenant();
        var arian = Tenant(ArianId, "Acme", "Server=acme-db");
        arian.UpsertVerifiedCustomDomain(Guid.NewGuid(), "acme.example");
        var delivery = Delivery(ambient, Store(ambient, arian));

        var home = await delivery.ResolveAsync(new CmsDeliveryResolveInput { Host = "acme.example", Path = "/" });

        home.StatusCode.ShouldBe(200);
        home.TenantId.ShouldBe(ArianId);
        home.Page.ShouldNotBeNull();
        home.Page!.Slug.ShouldBe(CMSConsts.HomeSlug);
        home.Page.Html.ShouldBe("acme-home");
        home.Page.Html.ShouldNotBe("sufi-marketing");
    }

    [Fact]
    public async Task Unverified_custom_domain_does_not_resolve_to_the_tenant_home_page()
    {
        var ambient = new AmbientTenant();
        var arian = Tenant(ArianId, "Acme", "Server=acme-db");
        arian.UpsertVerifiedCustomDomain(Guid.NewGuid(), "acme.example");
        arian.Domains.Single(domain => domain.Host == "acme.example").SetStatus(false, false);
        var pages = Substitute.For<IPublicCmsAppService>();
        var delivery = Delivery(ambient, Store(ambient, arian), pages);

        var home = await delivery.ResolveAsync(new CmsDeliveryResolveInput { Host = "acme.example", Path = "/" });

        home.StatusCode.ShouldBe(404);
        home.Page.ShouldBeNull();
        home.PublicHostMatched.ShouldBeFalse();
        await pages.DidNotReceive().GetPageAsync(Arg.Any<GetPublishedPageInput>());
    }

    [Fact]
    public async Task Removed_custom_domain_does_not_resolve()
    {
        var ambient = new AmbientTenant();
        var arian = Tenant(ArianId, "Acme", "Server=acme-db");
        arian.UpsertVerifiedCustomDomain(Guid.NewGuid(), "acme.example");
        arian.RemoveCustomDomain("acme.example").ShouldBeTrue();
        var gate = Gate(ambient, Store(ambient, arian));

        using var hold = await gate.OpenAsync("acme.example");

        hold.Reject.ShouldBeTrue();
        hold.Decision.Kind.ShouldBe(CmsPublicHostDecisionKind.Unknown);
        Page(ambient).ShouldBe("sufi-marketing");
    }

    [Fact]
    public async Task Verified_domain_change_updates_the_host_index_and_publishes()
    {
        var ambient = new AmbientTenant();
        var arian = Tenant(ArianId, "Acme", "Server=acme-db");
        var tenants = Substitute.For<ITenantRepository>();
        Guid? seen = Guid.NewGuid();
        tenants.FindAsync(ArianId, Arg.Any<bool>(), Arg.Any<CancellationToken>()).Returns(_ =>
        {
            seen = ambient.Id;
            return arian;
        });
        tenants.FindByDomainHostAsync(Arg.Any<string>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
            .Returns((Tenant)null!);
        var index = new CmsCustomDomainHostIndex(
            ambient,
            tenants,
            Substitute.For<ICmsCustomDomainRepository>(),
            Substitute.For<IGuidGenerator>());
        var cache = Substitute.For<IDistributedCache<CmsPublicHostMapCacheItem>>();
        var gate = new CmsPublicHostGate(
            ambient,
            Settings(),
            Substitute.For<ITenantDomainStore>(),
            cache,
            Options.Create(new CmsPublicHostOptions { MapCacheSeconds = 60, BaseDomain = "sufichain.com" }));
        var bus = Substitute.For<IDistributedEventBus>();
        var handler = new CmsPublicHostMapInvalidator(gate, bus, index);
        var domain = Verified(ArianId, "acme.example");

        using (ambient.Change(ArianId))
        {
            await handler.HandleEventAsync(new EntityUpdatedEventData<CmsCustomDomain>(domain));
        }

        seen.ShouldBeNull();
        arian.Domains.ShouldContain(item => item.Host == "acme.example" && item.IsVerified && item.IsActive);
        await tenants.Received(1).UpdateAsync(arian, true, Arg.Any<CancellationToken>());
        await cache.Received(1).RemoveAsync(CmsPublicHostMapCacheItem.Key);
        await bus.Received(1).PublishAsync(
            Arg.Is<CmsPublicHostMapInvalidatedEto>(eto => eto.TenantId == ArianId && eto.Host == "acme.example"));
        await handler.HandleEventAsync(new CmsPublicHostMapInvalidatedEto { TenantId = ArianId, Host = "acme.example" });
        await cache.Received(2).RemoveAsync(CmsPublicHostMapCacheItem.Key);
        await tenants.Received(1).UpdateAsync(arian, true, Arg.Any<CancellationToken>());
    }

    private static string Page(AmbientTenant ambient) =>
        ambient.Id == ArianId ? "acme-home" : "sufi-marketing";

    private static CmsDeliveryAppService Delivery(AmbientTenant ambient, ITenantDomainStore store, IPublicCmsAppService? pages = null)
    {
        pages ??= Substitute.For<IPublicCmsAppService>();
        pages.GetPageAsync(Arg.Any<GetPublishedPageInput>()).Returns(call =>
        {
            var html = ambient.Id == ArianId ? "acme-home" : "sufi-marketing";
            return new CmsPublishedPageDto
            {
                Slug = CMSConsts.HomeSlug,
                Kind = PageKind.Page,
                Culture = "en",
                Url = "/",
                Title = html,
                Html = html
            };
        });
        var siteRepository = Substitute.For<ISiteSettingsRepository>();
        siteRepository.FindCurrentAsync(Arg.Any<CancellationToken>())
            .Returns(new SiteSettings(Guid.NewGuid(), "en"));
        var service = new CmsDeliveryAppService(
            pages,
            Substitute.For<IPublicSeoAppService>(),
            new CmsSiteSettingsProvider(
                siteRepository,
                Substitute.For<IGuidGenerator>(),
                ambient,
                Substitute.For<ISettingProvider>()),
            new CmsSiteIdentityProvider(
                Substitute.For<ISettingProvider>(),
                Substitute.For<ISettingDefinitionManager>(),
                Substitute.For<IStringLocalizer<SufiCMSResource>>()),
            Substitute.For<IPageRepository>(),
            Substitute.For<IPublicMenuAppService>(),
            Gate(ambient, store));
        var services = new ServiceCollection();
        services.AddSingleton<ICurrentTenant>(ambient);
        services.AddSingleton<ILoggerFactory>(NullLoggerFactory.Instance);
        service.LazyServiceProvider = new AbpLazyServiceProvider(services.BuildServiceProvider());
        return service;
    }

    private static CmsPublicHostGate Gate(AmbientTenant ambient, ITenantDomainStore store) =>
        new(ambient, Settings(), store, Substitute.For<IDistributedCache<CmsPublicHostMapCacheItem>>(),
            Options.Create(new CmsPublicHostOptions { MapCacheSeconds = 0, BaseDomain = "sufichain.com" }));

    private static TenantDomainStore Store(AmbientTenant ambient, params Tenant[] tenants)
    {
        var repository = Substitute.For<ITenantRepository>();
        repository.GetListAsync(
                Arg.Any<string>(),
                Arg.Any<int>(),
                Arg.Any<int>(),
                Arg.Any<string>(),
                Arg.Any<bool>(),
                Arg.Any<CancellationToken>())
            .Returns(tenants.ToList());
        var cache = Substitute.For<IDistributedCache<TenantDomainMapCacheItem>>();
        cache.GetAsync(default!, default).ReturnsForAnyArgs((TenantDomainMapCacheItem?)null);
        return new TenantDomainStore(repository, ambient, cache);
    }

    private static ISettingProvider Settings()
    {
        var settings = Substitute.For<ISettingProvider>();
        settings.GetOrNullAsync(CMSSettings.PublicHostTenantSites).Returns("true");
        return settings;
    }

    private static CmsCustomDomain Verified(Guid tenantId, string host)
    {
        var domain = new CmsCustomDomain(Guid.NewGuid(), tenantId, host, "token");
        domain.MarkVerified(new DateTime(2026, 11, 15, 0, 0, 0, DateTimeKind.Utc));
        return domain;
    }

    private static NamedTenant Tenant(Guid id, string name, string? connection = null)
    {
        var tenant = new NamedTenant(id, name);
        if (!string.IsNullOrWhiteSpace(connection))
        {
            tenant.SetDefaultConnectionString(connection);
        }

        return tenant;
    }

    private sealed class NamedTenant : Tenant
    {
        public NamedTenant(Guid id, string name) : base(id, name, name)
        {
        }
    }

    private sealed class AmbientTenant : ICurrentTenant
    {
        private readonly AsyncLocal<Stack<Guid?>?> _stack = new();

        public bool IsAvailable => Id.HasValue;

        public Guid? Id => _stack.Value is { Count: > 0 } stack ? stack.Peek() : null;

        public string? Name => null;

        public IDisposable Change(Guid? id, string? name = null)
        {
            var stack = _stack.Value ??= new Stack<Guid?>();
            stack.Push(id);
            return new Pop(stack);
        }

        private sealed class Pop : IDisposable
        {
            private readonly Stack<Guid?> _stack;
            private bool _done;

            public Pop(Stack<Guid?> stack) => _stack = stack;

            public void Dispose()
            {
                if (_done || _stack.Count == 0)
                {
                    return;
                }

                _done = true;
                _stack.Pop();
            }
        }
    }
}
