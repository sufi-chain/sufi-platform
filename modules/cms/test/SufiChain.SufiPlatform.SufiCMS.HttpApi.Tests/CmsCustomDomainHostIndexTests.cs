using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Options;
using NSubstitute;
using Shouldly;
using SufiChain.SufiPlatform.SufiCMS.Delivery;
using SufiChain.SufiPlatform.SufiCMS.Data;
using SufiChain.SufiPlatform.SufiCMS.Settings;
using SufiChain.SufiPlatform.Tenants;
using Volo.Abp.Caching;
using Volo.Abp.Data;
using Volo.Abp.Guids;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Settings;
using Xunit;

namespace SufiChain.SufiPlatform.SufiCMS;

public class CmsCustomDomainHostIndexTests
{
    private static readonly Guid DemoId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
    private static readonly Guid ArianId = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb");

    [Fact]
    public async Task Backfill_copies_a_separate_database_domain_and_skips_a_tenant_seed()
    {
        var ambient = new AmbientTenant();
        var demo = new NamedTenant(DemoId, "Demo");
        demo.UpsertVerifiedCustomDomain(Guid.NewGuid(), "keep.example.com");
        var arian = new NamedTenant(ArianId, "Acme");
        arian.SetDefaultConnectionString("Server=acme-db");
        var tenants = Substitute.For<ITenantRepository>();
        tenants.GetListAsync(
                Arg.Any<string>(),
                Arg.Any<int>(),
                Arg.Any<int>(),
                Arg.Any<string>(),
                Arg.Any<bool>(),
                Arg.Any<CancellationToken>())
            .Returns([demo, arian]);
        tenants.FindByDomainHostAsync(Arg.Any<string>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
            .Returns(call =>
            {
                var host = call.ArgAt<string>(0);
                if (host == "keep.example.com")
                {
                    return demo;
                }

                return host == "demo.example" ? demo : null!;
            });
        var domains = Substitute.For<ICmsCustomDomainRepository>();
        domains.GetVerifiedListAsync(Arg.Any<CancellationToken>()).Returns(_ =>
        {
            if (ambient.Id == ArianId)
            {
                return Task.FromResult(new List<CmsCustomDomain>
                {
                    Verified(ArianId, "acme.example."),
                    Pending(ArianId, "pending.example.com"),
                    Verified(DemoId, "demo.example")
                });
            }

            return Task.FromResult(new List<CmsCustomDomain>());
        });
        var guids = Substitute.For<IGuidGenerator>();
        guids.Create().Returns(_ => Guid.NewGuid());
        var index = new CmsCustomDomainHostIndex(ambient, tenants, domains, guids);
        var contributor = new CmsCustomDomainHostIndexSeedContributor(index);

        await contributor.SeedAsync(new DataSeedContext(ArianId));
        await domains.DidNotReceive().GetVerifiedListAsync(Arg.Any<CancellationToken>());

        await contributor.SeedAsync(new DataSeedContext(null));

        arian.Domains.ShouldContain(domain => domain.Host == "acme.example" && domain.Type == TenantDomainType.Custom);
        arian.Domains.ShouldNotContain(domain => domain.Host == "pending.example.com");
        arian.Domains.ShouldNotContain(domain => domain.Host == "demo.example");
        demo.Domains.ShouldContain(domain => domain.Host == "keep.example.com");
        demo.Domains.ShouldNotContain(domain => domain.Host == "demo.example");
        await tenants.Received(1).UpdateAsync(arian, true, Arg.Any<CancellationToken>());
        await tenants.DidNotReceive().UpdateAsync(demo, true, Arg.Any<CancellationToken>());

        await contributor.SeedAsync(new DataSeedContext(null));
        await tenants.Received(1).UpdateAsync(arian, true, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Backfill_keeps_the_domain_after_the_host_cms_row_is_deleted()
    {
        var ambient = new AmbientTenant();
        var arian = new NamedTenant(ArianId, "Acme");
        arian.SetDefaultConnectionString("Server=acme-db");
        var tenants = Substitute.For<ITenantRepository>();
        tenants.GetListAsync(
                Arg.Any<string>(),
                Arg.Any<int>(),
                Arg.Any<int>(),
                Arg.Any<string>(),
                Arg.Any<bool>(),
                Arg.Any<CancellationToken>())
            .Returns([arian]);
        tenants.FindByDomainHostAsync(Arg.Any<string>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
            .Returns((Tenant)null!);
        var includeTenantRow = true;
        var domains = Substitute.For<ICmsCustomDomainRepository>();
        domains.GetVerifiedListAsync(Arg.Any<CancellationToken>()).Returns(_ =>
        {
            if (ambient.Id != ArianId || !includeTenantRow)
            {
                return Task.FromResult(new List<CmsCustomDomain>());
            }

            return Task.FromResult(new List<CmsCustomDomain>
            {
                Verified(ArianId, "acme.example"),
                HostFallbackRow(ArianId, "acme.example")
            });
        });
        var guids = Substitute.For<IGuidGenerator>();
        guids.Create().Returns(_ => Guid.NewGuid());
        var contributor = new CmsCustomDomainHostIndexSeedContributor(
            new CmsCustomDomainHostIndex(ambient, tenants, domains, guids));

        await contributor.SeedAsync(new DataSeedContext(null));
        includeTenantRow = false;
        await contributor.SeedAsync(new DataSeedContext(null));

        arian.Domains.ShouldContain(domain => domain.Host == "acme.example" && domain.IsVerified && domain.IsActive);
        await tenants.Received(1).UpdateAsync(arian, true, Arg.Any<CancellationToken>());
        var cache = Substitute.For<IDistributedCache<TenantDomainMapCacheItem>>();
        cache.GetAsync(default!, default).ReturnsForAnyArgs((TenantDomainMapCacheItem?)null);
        var gate = new CmsPublicHostGate(
            ambient,
            Settings(),
            new TenantDomainStore(tenants, ambient, cache),
            Substitute.For<IDistributedCache<CmsPublicHostMapCacheItem>>(),
            Options.Create(new CmsPublicHostOptions { MapCacheSeconds = 0, BaseDomain = "sufichain.com" }));

        using var hold = await gate.OpenAsync("acme.example");

        hold.Reject.ShouldBeFalse();
        hold.Decision.Kind.ShouldBe(CmsPublicHostDecisionKind.Tenant);
        hold.Decision.TenantId.ShouldBe(ArianId);
    }

    [Fact]
    public async Task Removed_domain_is_dropped_and_another_tenants_host_is_not_taken()
    {
        var ambient = new AmbientTenant();
        var arian = new NamedTenant(ArianId, "Acme");
        arian.SetDefaultConnectionString("Server=acme-db");
        arian.UpsertVerifiedCustomDomain(Guid.NewGuid(), "acme.example");
        var demo = new NamedTenant(DemoId, "Demo");
        demo.UpsertVerifiedCustomDomain(Guid.NewGuid(), "demo.example");
        var tenants = Substitute.For<ITenantRepository>();
        tenants.FindAsync(Arg.Any<Guid>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
            .Returns(call => call.ArgAt<Guid>(0) == ArianId ? arian : demo);
        tenants.FindByDomainHostAsync("acme.example", Arg.Any<bool>(), Arg.Any<CancellationToken>()).Returns(arian);
        tenants.FindByDomainHostAsync("demo.example", Arg.Any<bool>(), Arg.Any<CancellationToken>()).Returns(demo);
        var index = new CmsCustomDomainHostIndex(
            ambient,
            tenants,
            Substitute.For<ICmsCustomDomainRepository>(),
            Substitute.For<IGuidGenerator>());

        await index.ApplyAsync(Verified(ArianId, "demo.example"), removed: false);
        arian.Domains.ShouldNotContain(domain => domain.Host == "demo.example");
        await tenants.DidNotReceive().UpdateAsync(Arg.Any<Tenant>(), Arg.Any<bool>(), Arg.Any<CancellationToken>());

        await index.ApplyAsync(Verified(ArianId, "acme.example"), removed: true);
        arian.Domains.ShouldNotContain(domain => domain.Host == "acme.example");
        await tenants.Received(1).UpdateAsync(arian, true, Arg.Any<CancellationToken>());
    }

    private static CmsCustomDomain Verified(Guid tenantId, string host)
    {
        var domain = new CmsCustomDomain(Guid.NewGuid(), tenantId, host.Trim().TrimEnd('.').ToLowerInvariant(), "token");
        domain.MarkVerified(new DateTime(2026, 11, 15, 0, 0, 0, DateTimeKind.Utc));
        return domain;
    }

    private static CmsCustomDomain Pending(Guid tenantId, string host) =>
        new(Guid.NewGuid(), tenantId, host, "token");

    private static CmsCustomDomain HostFallbackRow(Guid tenantId, string host)
    {
        var domain = new CmsCustomDomain(
            Guid.Parse("821c42aa-0000-0000-0000-000000000001"),
            tenantId,
            host,
            "copied");
        domain.MarkVerified(new DateTime(2026, 11, 10, 0, 0, 0, DateTimeKind.Utc));
        return domain;
    }

    private static ISettingProvider Settings()
    {
        var settings = Substitute.For<ISettingProvider>();
        settings.GetOrNullAsync(CMSSettings.PublicHostTenantSites).Returns("true");
        return settings;
    }

    private sealed class NamedTenant : Tenant
    {
        public NamedTenant(Guid id, string name) : base(id, name, name)
        {
        }
    }

    private sealed class AmbientTenant : ICurrentTenant
    {
        private readonly AsyncLocal<Guid?> _current = new();

        public bool IsAvailable => Id.HasValue;

        public Guid? Id => _current.Value;

        public string? Name => null;

        public IDisposable Change(Guid? id, string? name = null)
        {
            var parent = _current.Value;
            _current.Value = id;
            return new Pop(_current, parent);
        }

        private sealed class Pop : IDisposable
        {
            private readonly AsyncLocal<Guid?> _current;
            private readonly Guid? _parent;
            private bool _done;

            public Pop(AsyncLocal<Guid?> current, Guid? parent)
            {
                _current = current;
                _parent = parent;
            }

            public void Dispose()
            {
                if (_done)
                {
                    return;
                }

                _done = true;
                _current.Value = _parent;
            }
        }
    }
}
