using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using SufiChain.SufiPlatform.Settings;
using SufiChain.SufiPlatform.SufiAI;
using SufiChain.SufiPlatform.SufiAI.Hooshvare.Permissions;
using SufiChain.SufiPlatform.SufiAI.Hooshvare.Settings;
using Volo.Abp;
using Volo.Abp.Authorization.Permissions;
using Volo.Abp.DependencyInjection;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Settings;
using Volo.Abp.Validation;

namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Playground.Tests;

public class HooshvareGatewaySettingsSectionTests
{
    [Fact]
    public async Task Gateway_limits_are_stored_inside_the_reader_ranges()
    {
        var store = new SectionMemorySettings();
        var service = Host(new HooshvareGatewaySettingsAppService(store, store));

        await service.UpdateAsync(Valid(maxAttempts: 3));

        Assert.Equal("3", store.Get(LlmGatewaySettings.MaxAttempts));
        Assert.Equal("0", store.Get(LlmGatewaySettings.MaxTurnSeconds));
        Assert.Contains(LlmGatewaySettings.MaxAttempts, store.GlobalWrites);
    }

    [Fact]
    public async Task A_tenant_save_does_not_throw_or_store_a_tenant_value()
    {
        var store = new SectionMemorySettings();
        var tenant = new HostTenant { Id = Guid.Parse("33333333-3333-3333-3333-333333333333") };
        var service = Host(new HooshvareGatewaySettingsAppService(store, store), tenant);

        await service.UpdateAsync(Valid(maxAttempts: 5));

        Assert.Null(store.Get(LlmGatewaySettings.MaxAttempts));
        Assert.Empty(store.GlobalWrites);
    }

    [Fact]
    public void Gateway_settings_permission_is_host_only()
    {
        var context = new PermissionDefinitionContext(new ServiceCollection().BuildServiceProvider());
        new AIHooshvarePermissionDefinitionProvider().Define(context);
        var permission = context.GetGroup(AIHooshvarePermissions.GroupName).GetPermissionOrNull(AIHooshvarePermissions.Settings);
        Assert.NotNull(permission);
        Assert.Equal(MultiTenancySides.Host, permission!.MultiTenancySide);
    }

    [Fact]
    public async Task Two_attempts_is_below_the_gateway_minimum()
    {
        var store = new SectionMemorySettings();
        var service = Host(new HooshvareGatewaySettingsAppService(store, store));

        var exception = await Assert.ThrowsAsync<AbpValidationException>(() => service.UpdateAsync(Valid(maxAttempts: 2)));
        Assert.Contains("Hooshvare:NumberOutOfRange", exception.ValidationErrors[0].ErrorMessage);
        Assert.Null(store.Get(LlmGatewaySettings.MaxAttempts));
    }

    [Fact]
    public void Number_out_of_range_text_includes_both_bounds()
    {
        var assembly = typeof(AIHooshvareResource).Assembly;
        foreach (var culture in new[] { "fa", "en", "ar", "es" })
        {
            var resourceName = assembly.GetManifestResourceNames().Single(name =>
                name.Contains("SufiAIHooshvare", StringComparison.Ordinal) &&
                name.EndsWith($".{culture}.json", StringComparison.Ordinal));
            using var stream = assembly.GetManifestResourceStream(resourceName);
            Assert.NotNull(stream);
            using var document = JsonDocument.Parse(stream!);
            var text = document.RootElement.GetProperty("texts").GetProperty("Hooshvare:NumberOutOfRange").GetString();
            Assert.NotNull(text);
            Assert.Contains("{0}", text);
            Assert.Contains("{1}", text);
        }
    }

    private static HooshvareGatewaySettingsDto Valid(int maxAttempts) => new()
    {
        MaxAttempts = maxAttempts,
        BaseDelayMs = 200,
        MaxDelayMs = 8000,
        RetryBudgetPercent = 10,
        BreakerErrorRatePercent = 50,
        BreakerMinimumSamples = 4,
        BreakerWindow = 8,
        BreakerOpenSeconds = 30,
        MaxToolRounds = 10,
        MaxTurnSeconds = 0
    };

    private static T Host<T>(T service, HostTenant? tenant = null) where T : Volo.Abp.Application.Services.ApplicationService
    {
        var services = new ServiceCollection();
        services.AddSingleton<ICurrentTenant>(tenant ?? new HostTenant());
        services.AddSingleton<IStringLocalizerFactory, KeyLocalizerFactory>();
        service.LazyServiceProvider = new AbpLazyServiceProvider(services.BuildServiceProvider());
        return service;
    }

    private sealed class HostTenant : ICurrentTenant
    {
        public bool IsAvailable => Id.HasValue;
        public Guid? Id { get; set; }
        public string? Name => null;
        public IDisposable Change(Guid? id, string? name = null) => new Noop();
        private sealed class Noop : IDisposable { public void Dispose() { } }
    }

    private sealed class KeyLocalizerFactory : IStringLocalizerFactory
    {
        public IStringLocalizer Create(Type resourceSource) => new KeyLocalizer();
        public IStringLocalizer Create(string baseName, string location) => new KeyLocalizer();

        private sealed class KeyLocalizer : IStringLocalizer
        {
            public LocalizedString this[string name] => new(name, name);
            public LocalizedString this[string name, params object[] arguments] =>
                new(name, name + ":" + string.Join(",", arguments));
            public IEnumerable<LocalizedString> GetAllStrings(bool includeParentCultures) => [];
        }
    }

    private sealed class SectionMemorySettings : ISettingProvider, ISettingManager
    {
        private readonly Dictionary<string, string?> _values = new(StringComparer.Ordinal);
        public List<string> GlobalWrites { get; } = new();
        public string? Get(string name) => _values.TryGetValue(name, out var value) ? value : null;
        public Task<string?> GetOrNullAsync(string name) => Task.FromResult(Get(name));
        public Task<List<SettingValue>> GetAllAsync(string[] names) => Task.FromResult(names.Select(name => new SettingValue(name, Get(name) ?? string.Empty)).ToList());
        public Task<List<SettingValue>> GetAllAsync() => Task.FromResult(_values.Select(pair => new SettingValue(pair.Key, pair.Value ?? string.Empty)).ToList());
        public Task<string?> GetOrNullAsync(string name, Guid? tenantId = null, bool fallback = true) => GetOrNullAsync(name);
        public Task SetAsync(string name, string? value, Guid? tenantId = null) { _values[name] = value; return Task.CompletedTask; }
        public Task<string?> GetOrNullGlobalAsync(string name) => GetOrNullAsync(name);
        public Task<string?> GetOrNullForTenantAsync(string name, Guid tenantId, bool fallback = true) => GetOrNullAsync(name);
        public Task<string?> GetOrNullForCurrentTenantAsync(string name, bool fallback = true) => GetOrNullAsync(name);
        public Task<string?> GetOrNullForUserAsync(Guid userId, string name, bool fallback = true) => GetOrNullAsync(name);
        public Task SetGlobalAsync(string name, string? value)
        {
            _values[name] = value;
            GlobalWrites.Add(name);
            return Task.CompletedTask;
        }

        public Task SetForTenantAsync(Guid tenantId, string name, string? value) =>
            throw new AbpException($"Setting '{name}' cannot be stored with the tenant provider.");
        public Task SetForUserAsync(Guid userId, string name, string? value) => SetAsync(name, value);
        public Task SetForCurrentTenantAsync(string name, string? value) => SetAsync(name, value);
        public Task SetForTenantOrGlobalAsync(Guid? tenantId, string name, string? value) =>
            tenantId.HasValue ? SetForTenantAsync(tenantId.Value, name, value) : SetGlobalAsync(name, value);
    }
}
