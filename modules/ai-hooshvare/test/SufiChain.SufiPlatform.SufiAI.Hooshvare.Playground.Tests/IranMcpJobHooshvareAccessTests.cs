using System.Reflection;
using System.Security.Claims;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using SufiChain.SufiPlatform.Localization;
using SufiFeatureChecker = SufiChain.SufiPlatform.Features.SufiFeatureChecker;
using SufiChain.SufiPlatform.SufiAI.Data;
using SufiChain.SufiPlatform.SufiAI.Hooshvare.Features;
using SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;
using Volo.Abp.Data;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Features;
using AbpFeatureChecker = Volo.Abp.Features.IFeatureChecker;
using Volo.Abp.Guids;
using Volo.Abp.Localization;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Security.Claims;
using Volo.Abp.Validation.StringValues;

namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Playground.Tests;

public class IranMcpJobHooshvareAccessTests
{
    [Fact]
    public async Task Host_seed_writes_each_definition_once_and_keeps_jobs_gated()
    {
        var seeder = new RecordingDefinitionSeeder();
        var contributor = Contributor(seeder, new RecordingLocalizationSeeder());

        await contributor.SeedAsync(new DataSeedContext(null));

        Assert.Equal(41, seeder.Definitions.Count);
        Assert.Equal(41, seeder.Definitions.Select(item => item.Key).Distinct(StringComparer.Ordinal).Count());
        Assert.Equal(13, seeder.Definitions.Count(item => item.RequiredFeatureName == SufiAiHooshvaresFeatures.IranMcp));
        Assert.Equal(28, seeder.Definitions.Count(item => item.RequiredFeatureName == null));
        Assert.Equal(6, seeder.Definitions.Count(item => IranMcpJobHooshvareAccess.IsGroupKey(item.Key)));
        Assert.All(
            seeder.Definitions.Where(item => IranMcpJobHooshvareAccess.IsGroupKey(item.Key)),
            item =>
            {
                Assert.True(item.DefaultEnabled);
                Assert.True(item.IsPublic);
            });
        Assert.All(
            seeder.Definitions.Where(item => !IranMcpJobHooshvareAccess.IsGroupKey(item.Key)),
            item => Assert.False(item.DefaultEnabled));
    }

    [Fact]
    public async Task Tenant_seed_does_not_copy_while_the_feature_is_off()
    {
        var seeder = new RecordingDefinitionSeeder();
        var contributor = Contributor(seeder, new RecordingLocalizationSeeder());
        var tenantId = Guid.NewGuid();
        var harness = FeatureHarness.Create(tenantId, editionId: Guid.NewGuid());
        var repository = MemoryHooshvares.Create();
        repository.Items.Add(HostJob());
        var resolver = Resolver(repository, harness);

        await contributor.SeedAsync(new DataSeedContext(tenantId));
        PlatformHooshvareRuntimeDto? visible;
        using (harness.Tenant.Change(tenantId, "acme"))
        {
            Assert.False(await harness.Checker.IsEnabledAsync(SufiAiHooshvaresFeatures.IranMcp));
            visible = await resolver.FindDefinitionByKeyAsync("IranMcp:ShoppingPrices");
        }

        Assert.Empty(seeder.Definitions);
        Assert.Null(visible);
        Assert.DoesNotContain(repository.Items, item => item.TenantId == tenantId);
        Assert.Single(repository.Items);
    }

    [Fact]
    public async Task Tenant_reads_the_host_job_when_the_edition_enables_the_feature()
    {
        var tenantId = Guid.NewGuid();
        var editionId = Guid.NewGuid();
        var harness = FeatureHarness.Create(tenantId, editionId);
        harness.Store.Set(SufiAiHooshvaresFeatures.IranMcp, EditionFeatureValueProvider.ProviderName, editionId.ToString(), "true");
        var repository = MemoryHooshvares.Create();
        var host = HostJob();
        repository.Items.Add(host);
        var resolver = Resolver(repository, harness);

        PlatformHooshvareRuntimeDto? visible;
        using (harness.Tenant.Change(tenantId, "acme"))
        {
            Assert.True(await harness.Checker.IsEnabledAsync(SufiAiHooshvaresFeatures.IranMcp));
            visible = await resolver.FindDefinitionByKeyAsync(host.Key!);
        }

        Assert.NotNull(visible);
        Assert.Equal(host.Id, visible.Id);
        Assert.Single(repository.Items);
        Assert.Null(repository.Items[0].TenantId);
    }

    [Fact]
    public async Task Tenant_reads_the_host_job_when_its_own_feature_value_is_on()
    {
        var tenantId = Guid.NewGuid();
        var editionId = Guid.NewGuid();
        var harness = FeatureHarness.Create(tenantId, editionId);
        harness.Store.Set(SufiAiHooshvaresFeatures.IranMcp, EditionFeatureValueProvider.ProviderName, editionId.ToString(), "false");
        harness.Store.Set(SufiAiHooshvaresFeatures.IranMcp, TenantFeatureValueProvider.ProviderName, tenantId.ToString(), "true");
        var repository = MemoryHooshvares.Create();
        var host = HostJob();
        repository.Items.Add(host);
        var resolver = Resolver(repository, harness);

        PlatformHooshvareRuntimeDto? visible;
        using (harness.Tenant.Change(tenantId, "acme"))
        {
            Assert.True(await harness.Checker.IsEnabledAsync(SufiAiHooshvaresFeatures.IranMcp));
            visible = await resolver.FindDefinitionByKeyAsync(host.Key!);
        }

        Assert.NotNull(visible);
        Assert.Equal(host.Id, visible.Id);
        Assert.Single(repository.Items);
    }

    [Fact]
    public void Host_job_rows_keep_the_catalog_filters()
    {
        var job = HostJob();
        Assert.False(job.IsPublic);

        Assert.False(IranMcpCatalogScope.Matches(job, new GetHooshvareCatalogInput
        {
            IncludePublicOnly = true,
        }));
        Assert.False(IranMcpCatalogScope.Matches(job, new GetHooshvareCatalogInput
        {
            Kind = HooshvareKind.Copilot,
        }));
        Assert.False(IranMcpCatalogScope.Matches(job, new GetHooshvareCatalogInput
        {
            Purpose = "OtherPurpose",
        }));
        Assert.True(IranMcpCatalogScope.Matches(job, new GetHooshvareCatalogInput()));
        Assert.True(IranMcpCatalogScope.Matches(job, new GetHooshvareCatalogInput
        {
            Kind = HooshvareKind.Assistant,
            Purpose = job.Purpose,
        }));
    }

    [Fact]
    public async Task Repeat_host_seed_does_not_insert_a_second_row()
    {
        var contributor = Contributor(null!, null!);
        var snapshot = contributor.GetSnapshots().Single(item => item.Key == "IranMcp:ShoppingPrices");
        var repository = MemoryHooshvares.Create();
        var tenant = new TestCurrentTenant();
        var seeder = new PlatformHooshvareDefinitionSeeder(
            repository.Repository,
            tenant,
            new NoWorkspaceSeeder(),
            new TestGuidGenerator(),
            new NoopSeedValidator(),
            new QuietLogger());

        await seeder.SeedAsync(snapshot.Definition, new DataSeedContext(null));
        await seeder.SeedAsync(snapshot.Definition, new DataSeedContext(null));

        var row = Assert.Single(repository.Items);
        Assert.Equal("IranMcp:ShoppingPrices", row.Key);
        Assert.Null(row.TenantId);
        Assert.Equal(SufiAiHooshvaresFeatures.IranMcp, row.RequiredFeatureName);
        Assert.False(row.IsEnabled);
    }

    private static IranMcpHooshvareDataSeedContributor Contributor(
        IPlatformHooshvareDefinitionSeeder seeder,
        ILocalizationTextSeeder localization)
    {
        return new IranMcpHooshvareDataSeedContributor(
            seeder,
            new HooshvareLocalizedShortcutPromptsBuilder(Options.Create(new AbpLocalizationOptions())),
            localization,
            MemoryHooshvares.Create().Repository);
    }

    private static PlatformHooshvareResolver Resolver(MemoryHooshvares repository, FeatureHarness harness)
    {
        var checker = new SufiFeatureChecker(harness.Checker);
        return new PlatformHooshvareResolver(
            repository.Repository,
            harness.Tenant,
            new HooshvareAvailabilityChecker(checker),
            new IranMcpJobHooshvareAccess(checker));
    }

    private static HooshvareDefinition HostJob()
    {
        return new HooshvareDefinition(
            Guid.NewGuid(),
            tenantId: null,
            sourceModule: "SufiAI.Hooshvare",
            displayName: "Hooshvare:IranMcp:ShoppingPrices:DisplayName",
            kind: HooshvareKind.Assistant,
            purpose: "IranMcpShoppingPrices",
            workspaceId: Guid.Empty,
            systemPrompt: "prompt",
            persistChatSession: false,
            isPublic: false,
            key: "IranMcp:ShoppingPrices",
            isStatic: true,
            defaultEnabled: false);
    }

    private sealed class RecordingDefinitionSeeder : IPlatformHooshvareDefinitionSeeder
    {
        public List<PlatformHooshvareSeedDefinition> Definitions { get; } = [];

        public Task SeedAsync(PlatformHooshvareSeedDefinition definition, DataSeedContext context, CancellationToken cancellationToken = default)
        {
            Assert.False(context.TenantId.HasValue);
            Definitions.Add(definition);
            return Task.CompletedTask;
        }
    }

    private sealed class RecordingLocalizationSeeder : ILocalizationTextSeeder
    {
        public Task UpsertAsync(string resourceName, string key, IReadOnlyDictionary<string, string> cultureValues, Guid? tenantId = null, bool overwriteExisting = false, CancellationToken cancellationToken = default)
            => Task.CompletedTask;

        public Task UpsertManyAsync(string resourceName, IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>> keysByCulture, Guid? tenantId = null, bool overwriteExisting = false, CancellationToken cancellationToken = default)
            => Task.CompletedTask;

        public Task ReplaceKeyValuesAsync(string resourceName, string key, IReadOnlyDictionary<string, string> cultureValues, Guid? tenantId = null, CancellationToken cancellationToken = default)
            => Task.CompletedTask;

        public Task<string?> FindValueAsync(string resourceName, string cultureName, string key, Guid? tenantId = null, CancellationToken cancellationToken = default)
            => Task.FromResult<string?>(null);
    }

    private sealed class NoopSeedValidator : IPlatformHooshvareSeedValidator
    {
        public Task ValidateAsync(PlatformHooshvareSeedDefinition definition, CancellationToken cancellationToken = default)
            => Task.CompletedTask;
    }

    private sealed class NoWorkspaceSeeder : IDefaultAiWorkspaceSeeder
    {
        public Task<Guid?> EnsureDefaultWorkspaceAsync(CancellationToken cancellationToken = default)
            => Task.FromResult<Guid?>(null);

        public Task<Guid?> EnsureDefaultWorkspaceAsync(Guid? tenantId, CancellationToken cancellationToken = default)
            => Task.FromResult<Guid?>(null);
    }

    private sealed class TestGuidGenerator : IGuidGenerator
    {
        public Guid Create() => Guid.NewGuid();
    }

    private sealed class QuietLogger : ILogger<PlatformHooshvareDefinitionSeeder>
    {
        public IDisposable BeginScope<TState>(TState state) where TState : notnull => Empty.Instance;

        public bool IsEnabled(LogLevel logLevel) => false;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
        {
        }

        private sealed class Empty : IDisposable
        {
            public static readonly Empty Instance = new();

            public void Dispose()
            {
            }
        }
    }

    private sealed class TestCurrentTenant : ICurrentTenant
    {
        public bool IsAvailable => Id.HasValue;

        public Guid? Id { get; private set; }

        public string? Name { get; private set; }

        public IDisposable Change(Guid? id, string? name = null)
        {
            var previous = (Id, Name);
            Id = id;
            Name = name;
            return new Pop(() =>
            {
                Id = previous.Id;
                Name = previous.Name;
            });
        }

        private sealed class Pop : IDisposable
        {
            private readonly Action _restore;

            public Pop(Action restore) => _restore = restore;

            public void Dispose() => _restore();
        }
    }

    private sealed class MapFeatureStore : IFeatureStore
    {
        private readonly Dictionary<(string Name, string Provider, string Key), string> _values = new();

        public void Set(string name, string providerName, string providerKey, string value)
        {
            _values[(name, providerName, providerKey)] = value;
        }

        public Task<string?> GetOrNullAsync(string name, string? providerName, string? providerKey)
        {
            _values.TryGetValue((name, providerName ?? string.Empty, providerKey ?? string.Empty), out var value);
            return Task.FromResult(value);
        }
    }

    private sealed class MapTenantStore : ITenantStore
    {
        private readonly TenantConfiguration _tenant;

        public MapTenantStore(TenantConfiguration tenant) => _tenant = tenant;

        public TenantConfiguration? Find(string normalizedName) => null;

        public TenantConfiguration? Find(Guid id) => id == _tenant.Id ? _tenant : null;

        public Task<TenantConfiguration?> FindAsync(string normalizedName)
            => Task.FromResult(Find(normalizedName));

        public Task<TenantConfiguration?> FindAsync(Guid id)
            => Task.FromResult(Find(id));

        public Task<IReadOnlyList<TenantConfiguration>> GetListAsync(bool includeDetails = false)
            => Task.FromResult<IReadOnlyList<TenantConfiguration>>([_tenant]);
    }

    private sealed class EmptyPrincipalAccessor : ICurrentPrincipalAccessor
    {
        public ClaimsPrincipal Principal { get; } = new(new ClaimsIdentity());

        public IDisposable Change(ClaimsPrincipal principal) => new Pop();

        private sealed class Pop : IDisposable
        {
            public void Dispose()
            {
            }
        }
    }

    private sealed class FixedFeatureDefinitions : IFeatureDefinitionManager
    {
        private readonly Dictionary<string, FeatureDefinition> _features;

        public FixedFeatureDefinitions()
        {
            _features = new Dictionary<string, FeatureDefinition>(StringComparer.Ordinal)
            {
                [SufiAiHooshvaresFeatures.Enable] = new(SufiAiHooshvaresFeatures.Enable, "true", valueType: new ToggleStringValueType()),
                [SufiAiHooshvaresFeatures.IranMcp] = new(SufiAiHooshvaresFeatures.IranMcp, SufiAiHooshvaresFeatures.IranMcpDefaultValue, valueType: new ToggleStringValueType())
            };
        }

        public Task<FeatureDefinition> GetAsync(string name) => Task.FromResult(_features[name]);

        public Task<IReadOnlyList<FeatureDefinition>> GetAllAsync()
            => Task.FromResult<IReadOnlyList<FeatureDefinition>>(_features.Values.ToList());

        public Task<FeatureDefinition?> GetOrNullAsync(string name)
        {
            _features.TryGetValue(name, out var feature);
            return Task.FromResult(feature);
        }

        public Task<IReadOnlyList<FeatureGroupDefinition>> GetGroupsAsync()
            => Task.FromResult<IReadOnlyList<FeatureGroupDefinition>>([]);
    }

    private sealed class FeatureHarness
    {
        public required TestCurrentTenant Tenant { get; init; }

        public required MapFeatureStore Store { get; init; }

        public required AbpFeatureChecker Checker { get; init; }

        public static FeatureHarness Create(Guid tenantId, Guid editionId)
        {
            var tenant = new TestCurrentTenant();
            var store = new MapFeatureStore();
            var configuration = new TenantConfiguration(tenantId, "acme")
            {
                EditionId = editionId,
                IsActive = true
            };
            var services = new ServiceCollection();
            services.AddSingleton<IFeatureStore>(store);
            services.AddSingleton<ICurrentTenant>(tenant);
            services.AddSingleton<ITenantStore>(new MapTenantStore(configuration));
            services.AddSingleton<ICurrentPrincipalAccessor>(new EmptyPrincipalAccessor());
            services.AddSingleton<DefaultValueFeatureValueProvider>();
            services.AddSingleton<EditionFeatureValueProvider>();
            services.AddSingleton<TenantFeatureValueProvider>();
            var options = new AbpFeatureOptions();
            options.ValueProviders.Add(typeof(DefaultValueFeatureValueProvider));
            options.ValueProviders.Add(typeof(EditionFeatureValueProvider));
            options.ValueProviders.Add(typeof(TenantFeatureValueProvider));
            var wrapped = Options.Create(options);
            services.AddSingleton<IOptions<AbpFeatureOptions>>(wrapped);
            var provider = services.BuildServiceProvider();
            var checker = new FeatureChecker(
                wrapped,
                provider,
                new FixedFeatureDefinitions(),
                new FeatureValueProviderManager(provider, wrapped));
            return new FeatureHarness
            {
                Tenant = tenant,
                Store = store,
                Checker = checker
            };
        }
    }
}

class MemoryHooshvares : DispatchProxy
{
    public List<HooshvareDefinition> Items { get; } = [];

    public IHooshvareDefinitionRepository Repository => (IHooshvareDefinitionRepository)(object)this;

    public static MemoryHooshvares Create()
    {
        var proxy = DispatchProxy.Create<IHooshvareDefinitionRepository, MemoryHooshvares>();
        return (MemoryHooshvares)(object)proxy;
    }

    protected override object? Invoke(MethodInfo? targetMethod, object?[]? args)
    {
        ArgumentNullException.ThrowIfNull(targetMethod);
        args ??= [];
        switch (targetMethod.Name)
        {
            case "FindByKeyAsync":
            {
                var key = (string)args[0]!;
                var tenantId = (Guid?)args[1];
                var found = Items.FirstOrDefault(item => item.Key == key && item.TenantId == tenantId && !item.IsDeleted);
                return Task.FromResult(found);
            }
            case "InsertAsync":
            {
                var entity = (HooshvareDefinition)args[0]!;
                Items.Add(entity);
                return Task.FromResult(entity);
            }
            case "UpdateAsync":
                return Task.FromResult((HooshvareDefinition)args[0]!);
            case "get_EntityName":
                return nameof(HooshvareDefinition);
            case "get_ProviderName":
                return "memory";
            case "get_IsChangeTrackingEnabled":
                return (bool?)false;
            case "set_EntityName":
                return null;
            default:
                throw new NotSupportedException(targetMethod.Name);
        }
    }
}
