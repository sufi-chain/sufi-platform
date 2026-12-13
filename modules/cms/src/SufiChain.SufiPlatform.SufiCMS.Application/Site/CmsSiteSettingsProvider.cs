using Volo.Abp.DependencyInjection;
using Volo.Abp.Guids;
using Volo.Abp.Localization;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Settings;

namespace SufiChain.SufiPlatform.SufiCMS.Site;

public class CmsSiteSettingsProvider : ITransientDependency
{
    protected ISiteSettingsRepository Repository { get; }
    protected IGuidGenerator GuidGenerator { get; }
    protected ICurrentTenant CurrentTenant { get; }
    protected ISettingProvider SettingProvider { get; }

    public CmsSiteSettingsProvider(
        ISiteSettingsRepository repository,
        IGuidGenerator guidGenerator,
        ICurrentTenant currentTenant,
        ISettingProvider settingProvider)
    {
        Repository = repository;
        GuidGenerator = guidGenerator;
        CurrentTenant = currentTenant;
        SettingProvider = settingProvider;
    }

    public virtual Task<SiteSettings?> FindAsync(CancellationToken cancellationToken = default)
    {
        return Repository.FindCurrentAsync(cancellationToken);
    }

    public virtual async Task<SiteSettings> GetOrCreateAsync(CancellationToken cancellationToken = default)
    {
        var settings = await Repository.FindCurrentAsync(cancellationToken);
        if (settings != null)
        {
            return settings;
        }

        settings = new SiteSettings(GuidGenerator.Create(), await GetPlatformDefaultCultureAsync(), CurrentTenant.Id);
        return await Repository.InsertAsync(settings, autoSave: true, cancellationToken: cancellationToken);
    }

    public virtual async Task<string> GetDefaultCultureAsync(CancellationToken cancellationToken = default)
    {
        var settings = await Repository.FindCurrentAsync(cancellationToken);
        return settings?.DefaultCulture ?? await GetPlatformDefaultCultureAsync();
    }

    protected virtual async Task<string> GetPlatformDefaultCultureAsync()
    {
        var value = await SettingProvider.GetOrNullAsync(LocalizationSettingNames.DefaultLanguage);
        var culture = value?.Split(';', StringSplitOptions.RemoveEmptyEntries).FirstOrDefault()?.Trim();
        return string.IsNullOrWhiteSpace(culture) ? "en" : culture;
    }
}
