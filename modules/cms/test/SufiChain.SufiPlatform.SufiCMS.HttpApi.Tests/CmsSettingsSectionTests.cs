using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using Shouldly;
using SufiChain.SufiPlatform.Settings;
using SufiChain.SufiPlatform.SufiCMS.Settings;
using Volo.Abp;
using Volo.Abp.DependencyInjection;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Settings;
using Volo.Abp.Validation;
using Xunit;

namespace SufiChain.SufiPlatform.SufiCMS;

public class CmsSettingsSectionTests
{
    [Fact]
    public async Task Empty_hooshvare_names_clear_and_engagement_stays_off_until_saved()
    {
        var store = new SectionMemorySettings();
        var service = Host(new CmsSettingsAppService(store, store));

        var loaded = await service.GetAsync();
        loaded.EngagementEnabled.ShouldBeFalse();
        loaded.PublicHostTenantSites.ShouldBeFalse();

        await service.UpdateAsync(new CmsSettingsDto
        {
            HooshvareSiteBuilder = "  ",
            HooshvareWriter = " writer ",
            EngagementEnabled = true
        });

        store.Get(CMSSettings.HooshvareSiteBuilder).ShouldBeNull();
        store.Get(CMSSettings.HooshvareWriter).ShouldBe("writer");
        store.Get(CMSSettings.EngagementEnabled).ShouldBe("true");
        store.Get(CMSSettings.PublicHostTenantSites).ShouldBe("false");
        store.Provider(CMSSettings.PublicHostTenantSites).ShouldBe("G");
    }

    [Fact]
    public async Task A_tenant_save_does_not_throw_or_overwrite_the_host_switch()
    {
        var store = new SectionMemorySettings();
        store.Seed(CMSSettings.PublicHostTenantSites, "false");
        var service = Host(new CmsSettingsAppService(store, store), Guid.Parse("44444444-4444-4444-4444-444444444444"));

        await service.UpdateAsync(new CmsSettingsDto
        {
            HooshvareWriter = " writer ",
            EngagementEnabled = true,
            PublicHostTenantSites = true
        });

        store.Get(CMSSettings.HooshvareWriter).ShouldBe("writer");
        store.Get(CMSSettings.EngagementEnabled).ShouldBe("true");
        store.Get(CMSSettings.PublicHostTenantSites).ShouldBe("false");
        store.Provider(CMSSettings.PublicHostTenantSites).ShouldBeNull();
    }

    [Fact]
    public async Task A_hooshvare_name_longer_than_128_characters_is_rejected()
    {
        var store = new SectionMemorySettings();
        var service = Host(new CmsSettingsAppService(store, store));

        var exception = await Should.ThrowAsync<AbpValidationException>(() => service.UpdateAsync(new CmsSettingsDto
        {
            HooshvareSiteBuilder = new string('a', 129)
        }));

        (exception.ValidationErrors[0].ErrorMessage ?? string.Empty).ShouldContain("Settings:Cms:HooshvareName:TooLong");
        store.Get(CMSSettings.HooshvareSiteBuilder).ShouldBeNull();
    }

    private static T Host<T>(T service, Guid? tenantId = null) where T : Volo.Abp.Application.Services.ApplicationService
    {
        var services = new ServiceCollection();
        services.AddSingleton<ICurrentTenant>(new HostTenant(tenantId));
        services.AddSingleton<IStringLocalizerFactory, KeyLocalizerFactory>();
        service.LazyServiceProvider = new AbpLazyServiceProvider(services.BuildServiceProvider());
        return service;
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

    private sealed class HostTenant : ICurrentTenant
    {
        public HostTenant(Guid? id) => Id = id;
        public bool IsAvailable => Id.HasValue;
        public Guid? Id { get; }
        public string? Name => null;
        public IDisposable Change(Guid? id, string? name = null) => new Noop();
        private sealed class Noop : IDisposable { public void Dispose() { } }
    }

    private sealed class SectionMemorySettings : ISettingProvider, ISettingManager
    {
        private readonly Dictionary<string, string?> _values = new(StringComparer.Ordinal);
        private readonly Dictionary<string, string> _providers = new(StringComparer.Ordinal);
        public void Seed(string name, string? value) => _values[name] = value;
        public string? Get(string name) => _values.TryGetValue(name, out var value) ? value : null;
        public string? Provider(string name) => _providers.TryGetValue(name, out var provider) ? provider : null;
        public Task<string?> GetOrNullAsync(string name) => Task.FromResult(Get(name));
        public Task<List<SettingValue>> GetAllAsync(string[] names) => Task.FromResult(names.Select(name => new SettingValue(name, Get(name) ?? string.Empty)).ToList());
        public Task<List<SettingValue>> GetAllAsync() => Task.FromResult(_values.Select(pair => new SettingValue(pair.Key, pair.Value ?? string.Empty)).ToList());
        public Task<string?> GetOrNullAsync(string name, Guid? tenantId = null, bool fallback = true) => GetOrNullAsync(name);
        public Task SetAsync(string name, string? value, Guid? tenantId = null) =>
            SetForTenantOrGlobalAsync(tenantId, name, value);
        public Task<string?> GetOrNullGlobalAsync(string name) => GetOrNullAsync(name);
        public Task<string?> GetOrNullForTenantAsync(string name, Guid tenantId, bool fallback = true) => GetOrNullAsync(name);
        public Task<string?> GetOrNullForCurrentTenantAsync(string name, bool fallback = true) => GetOrNullAsync(name);
        public Task<string?> GetOrNullForUserAsync(Guid userId, string name, bool fallback = true) => GetOrNullAsync(name);
        public Task SetGlobalAsync(string name, string? value)
        {
            _values[name] = value;
            _providers[name] = "G";
            return Task.CompletedTask;
        }

        public Task SetForTenantAsync(Guid tenantId, string name, string? value)
        {
            if (name == CMSSettings.PublicHostTenantSites)
            {
                throw new AbpException($"Setting '{name}' cannot be stored with the tenant provider.");
            }

            _values[name] = value;
            _providers[name] = "T";
            return Task.CompletedTask;
        }
        public Task SetForUserAsync(Guid userId, string name, string? value) => SetAsync(name, value);
        public Task SetForCurrentTenantAsync(string name, string? value) => SetAsync(name, value);
        public Task SetForTenantOrGlobalAsync(Guid? tenantId, string name, string? value) =>
            tenantId.HasValue ? SetForTenantAsync(tenantId.Value, name, value) : SetGlobalAsync(name, value);
    }
}
