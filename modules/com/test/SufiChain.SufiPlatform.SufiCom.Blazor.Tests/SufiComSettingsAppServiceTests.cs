using Microsoft.Extensions.DependencyInjection;
using Xunit;
using Microsoft.Extensions.Localization;
using Shouldly;
using SufiChain.SufiPlatform.Settings;
using SufiChain.SufiPlatform.SufiCom.Settings;
using Volo.Abp.DependencyInjection;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Settings;
using Volo.Abp.Validation;

namespace SufiChain.SufiPlatform.SufiCom.Blazor.Tests;

public class SufiComSettingsAppServiceTests
{
    [Fact]
    public async Task A_missing_default_timeout_falls_back_to_zero()
    {
        var store = new SectionMemorySettings();
        var service = Host(new SufiComSettingsAppService(store, store));

        var loaded = await service.GetAsync();

        loaded.DefaultTimeoutSeconds.ShouldBe(0);
        loaded.LogRetentionDays.ShouldBe(90);
    }

    [Fact]
    public async Task An_unparseable_default_timeout_falls_back_to_zero()
    {
        var store = new SectionMemorySettings();
        store.Seed(SufiComSettings.DefaultTimeoutSeconds, "nope");
        var service = Host(new SufiComSettingsAppService(store, store));

        var loaded = await service.GetAsync();

        loaded.DefaultTimeoutSeconds.ShouldBe(0);
    }

    [Fact]
    public async Task A_timeout_over_one_hour_uses_the_localized_range_message()
    {
        var store = new SectionMemorySettings();
        var service = Host(new SufiComSettingsAppService(store, store));

        var exception = await Should.ThrowAsync<AbpValidationException>(() => service.UpdateAsync(new SufiComSettingsDto
        {
            LogRetentionDays = 90,
            DefaultTimeoutSeconds = 3601
        }));

        (exception.ValidationErrors[0].ErrorMessage ?? string.Empty).ShouldContain("Settings:SufiCom:DefaultTimeout:Invalid");
        store.Get(SufiComSettings.DefaultTimeoutSeconds).ShouldBeNull();
    }

    [Fact]
    public async Task Negative_retention_uses_the_localized_range_message()
    {
        var store = new SectionMemorySettings();
        var service = Host(new SufiComSettingsAppService(store, store));

        var exception = await Should.ThrowAsync<AbpValidationException>(() => service.UpdateAsync(new SufiComSettingsDto
        {
            LogRetentionDays = -1,
            DefaultTimeoutSeconds = 0
        }));

        (exception.ValidationErrors[0].ErrorMessage ?? string.Empty).ShouldContain("Settings:SufiCom:LogRetentionDays:Invalid");
    }

    private static T Host<T>(T service) where T : Volo.Abp.Application.Services.ApplicationService
    {
        var services = new ServiceCollection();
        services.AddSingleton<ICurrentTenant, HostTenant>();
        services.AddSingleton<IStringLocalizerFactory, KeyLocalizerFactory>();
        service.LazyServiceProvider = new AbpLazyServiceProvider(services.BuildServiceProvider());
        return service;
    }

    private sealed class HostTenant : ICurrentTenant
    {
        public bool IsAvailable => false;
        public Guid? Id => null;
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
            public LocalizedString this[string name, params object[] arguments] => new(name, name);
            public IEnumerable<LocalizedString> GetAllStrings(bool includeParentCultures) => [];
        }
    }

    private sealed class SectionMemorySettings : ISettingProvider, ISettingManager
    {
        private readonly Dictionary<string, string?> _values = new(StringComparer.Ordinal);
        public void Seed(string name, string? value) => _values[name] = value;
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
        public Task SetGlobalAsync(string name, string? value) => SetAsync(name, value);
        public Task SetForTenantAsync(Guid tenantId, string name, string? value) => SetAsync(name, value);
        public Task SetForUserAsync(Guid userId, string name, string? value) => SetAsync(name, value);
        public Task SetForCurrentTenantAsync(string name, string? value) => SetAsync(name, value);
        public Task SetForTenantOrGlobalAsync(Guid? tenantId, string name, string? value) => SetAsync(name, value);
    }
}
