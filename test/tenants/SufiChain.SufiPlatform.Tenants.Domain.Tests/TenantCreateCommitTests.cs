using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using NSubstitute;
using Shouldly;
using Volo.Abp.Authorization;
using Volo.Abp.Caching;
using Volo.Abp.Data;
using Volo.Abp.DependencyInjection;
using Volo.Abp.EventBus;
using Volo.Abp.EventBus.Distributed;
using Volo.Abp.EventBus.Local;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Timing;
using Volo.Abp.Uow;
using Xunit;

namespace SufiChain.SufiPlatform.Tenants;

public class TenantCreateCommitTests
{
    [Fact]
    public async Task Create_commits_the_tenant_before_the_seed_reads_it()
    {
        var harness = new Harness();
        var created = await harness.CreateAsync();

        created.Name.ShouldBe("acme");
        created.IsActive.ShouldBeTrue();
        harness.Seeder.CompletedWhenSeedStarted.ShouldBe(1);
        harness.Seeder.Seeded.ShouldBeTrue();
        await harness.Bus.Received(1).PublishAsync(
            Arg.Is<TenantCreatedEto>(eto => eto.Id == harness.Tenant.Id && eto.Name == "acme"),
            Arg.Any<bool>(),
            Arg.Any<bool>());
        await harness.Cache.Received(1).RemoveManyAsync(
            Arg.Is<IEnumerable<string>>(keys => keys.Contains(
                TenantConfigurationCacheItem.CalculateCacheKey(harness.Tenant.Id, null))),
            Arg.Any<bool?>(),
            false,
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Failed_seed_leaves_the_committed_tenant_inactive_and_skips_the_event()
    {
        var harness = new Harness(new InvalidOperationException("admin seed failed"));

        var error = await Should.ThrowAsync<Volo.Abp.BusinessException>(() => harness.CreateAsync());

        error.Code.ShouldBe(TenantsErrorCodes.TenantSeedFailed);
        error.Data["TenantId"].ShouldBe(harness.Tenant.Id);
        harness.Tenant.IsActive.ShouldBeFalse();
        harness.Seeder.CompletedWhenSeedStarted.ShouldBe(1);
        await harness.Bus.DidNotReceive().PublishAsync(
            Arg.Any<TenantCreatedEto>(),
            Arg.Any<bool>(),
            Arg.Any<bool>());
    }

    private sealed class Harness
    {
        public Harness(Exception seedFailure = null)
        {
            Tenant = new TestTenant(Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb"), "acme");
            var tenants = Substitute.For<ITenantRepository>();
            tenants.InsertAsync(Arg.Any<Tenant>(), true, Arg.Any<CancellationToken>())
                .Returns(call => call.Arg<Tenant>());
            tenants.GetAsync(Tenant.Id, Arg.Any<bool>(), Arg.Any<CancellationToken>()).Returns(Tenant);
            tenants.UpdateAsync(Arg.Any<Tenant>(), true, Arg.Any<CancellationToken>())
                .Returns(call => call.Arg<Tenant>());

            var manager = Substitute.For<ITenantManager>();
            manager.CreateAsync(Tenant.Name).Returns(Tenant);

            Counter = new CompletionCounter();
            Seeder = new ProbeSeeder(Counter, seedFailure);
            Bus = Substitute.For<IDistributedEventBus>();
            Cache = Substitute.For<IDistributedCache<TenantConfigurationCacheItem>>();

            var services = new ServiceCollection();
            services.AddSingleton<IAmbientUnitOfWork, AmbientUnitOfWork>();
            services.AddSingleton<IUnitOfWorkManager, UnitOfWorkManager>();
            services.AddTransient<IUnitOfWork>(sp => new CountingUnitOfWork(
                sp,
                sp.GetRequiredService<IUnitOfWorkEventPublisher>(),
                sp.GetRequiredService<IOptions<AbpUnitOfWorkDefaultOptions>>(),
                Counter));
            services.AddTransient<IUnitOfWorkEventPublisher, UnitOfWorkEventPublisher>();
            services.AddSingleton(Options.Create(new AbpUnitOfWorkDefaultOptions()));
            var clock = Substitute.For<IClock>();
            clock.Now.Returns(new DateTime(2026, 12, 14, 0, 0, 0, DateTimeKind.Utc));
            services.AddSingleton(clock);
            services.AddSingleton<ICurrentTenant>(new MutableCurrentTenant());
            services.AddSingleton(Substitute.For<ILocalEventBus>());
            services.AddSingleton(Bus);
            services.AddSingleton(Cache);
            services.AddSingleton<ILoggerFactory>(NullLoggerFactory.Instance);
            var authorization = Substitute.For<IAbpAuthorizationService>();
            authorization.AuthorizeAsync(Arg.Any<ClaimsPrincipal>(), Arg.Any<object>(), Arg.Any<string>())
                .Returns(AuthorizationResult.Success());
            services.AddSingleton<IAuthorizationService>(authorization);

            var provider = services.BuildServiceProvider();
            Service = new TenantAppService(
                tenants,
                manager,
                Seeder,
                Bus,
                new TenantDedicatedSchemaMigrator(tenants, Array.Empty<ITenantSchemaMigrator>()))
            {
                LazyServiceProvider = new AbpLazyServiceProvider(provider)
            };
            UnitOfWorkManager = provider.GetRequiredService<IUnitOfWorkManager>();
        }

        public Tenant Tenant { get; }
        public ProbeSeeder Seeder { get; }
        public IDistributedEventBus Bus { get; }
        public IDistributedCache<TenantConfigurationCacheItem> Cache { get; }
        public CompletionCounter Counter { get; }
        public TenantAppService Service { get; }
        public IUnitOfWorkManager UnitOfWorkManager { get; }

        public async Task<TenantDto> CreateAsync()
        {
            var unitOfWork = UnitOfWorkManager.Begin(new AbpUnitOfWorkOptions());
            try
            {
                var created = await Service.CreateAsync(new TenantCreateDto
                {
                    Name = "acme",
                    AdminEmailAddress = "owner@acme.test",
                    AdminPassword = "Dialog-Admin-Pass-94"
                });
                await unitOfWork.CompleteAsync();
                return created;
            }
            finally
            {
                // An incomplete unit of work throws on dispose. Keep the create exception.
                try
                {
                    unitOfWork.Dispose();
                }
                catch (InvalidOperationException)
                {
                }
            }
        }
    }

    private sealed class CompletionCounter
    {
        public int Count;
    }

    private sealed class CountingUnitOfWork : UnitOfWork
    {
        private readonly CompletionCounter _counter;

        public CountingUnitOfWork(
            IServiceProvider serviceProvider,
            IUnitOfWorkEventPublisher unitOfWorkEventPublisher,
            IOptions<AbpUnitOfWorkDefaultOptions> options,
            CompletionCounter counter)
            : base(serviceProvider, unitOfWorkEventPublisher, options)
        {
            _counter = counter;
        }

        public override async Task CompleteAsync(CancellationToken cancellationToken = default)
        {
            await base.CompleteAsync(cancellationToken);
            _counter.Count++;
        }
    }

    private sealed class ProbeSeeder : IDataSeeder
    {
        private readonly CompletionCounter _counter;
        private readonly Exception _failure;

        public ProbeSeeder(CompletionCounter counter, Exception failure)
        {
            _counter = counter;
            _failure = failure;
        }

        public int CompletedWhenSeedStarted { get; private set; }

        public bool Seeded { get; private set; }

        public Task SeedAsync(DataSeedContext context)
        {
            CompletedWhenSeedStarted = _counter.Count;
            if (_failure != null)
            {
                throw _failure;
            }

            Seeded = true;
            return Task.CompletedTask;
        }
    }

    private sealed class MutableCurrentTenant : ICurrentTenant
    {
        public bool IsAvailable => Id.HasValue;

        public Guid? Id { get; private set; }

        public string Name { get; private set; }

        public IDisposable Change(Guid? id, string name = null)
        {
            var previousId = Id;
            var previousName = Name;
            Id = id;
            Name = name;
            return new Restore(() =>
            {
                Id = previousId;
                Name = previousName;
            });
        }

        private sealed class Restore : IDisposable
        {
            private readonly Action _restore;

            public Restore(Action restore) => _restore = restore;

            public void Dispose() => _restore();
        }
    }

    private sealed class TestTenant : Tenant
    {
        public TestTenant(Guid id, string name) : base(id, name, name.ToUpperInvariant())
        {
        }
    }
}
