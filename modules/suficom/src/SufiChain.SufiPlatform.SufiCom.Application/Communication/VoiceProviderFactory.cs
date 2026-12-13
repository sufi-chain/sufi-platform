using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using SufiChain.SufiPlatform.Application.Services;
using SufiChain.SufiPlatform.SufiCom.Channels;
using SufiChain.SufiPlatform.SufiCom.Configuration;
using SufiChain.SufiPlatform.SufiCom.Settings;
using Volo.Abp;

namespace SufiChain.SufiPlatform.SufiCom.Communication;

public class VoiceProviderFactory : SufiApplicationService
{
    protected ProviderRegistry Registry { get; }
    new IServiceProvider ServiceProvider { get; }
    new ILogger<VoiceProviderFactory> Logger { get; }

    public VoiceProviderFactory(
        ProviderRegistry registry,
        IServiceProvider serviceProvider,
        ILogger<VoiceProviderFactory> logger)
    {
        Registry = registry;
        ServiceProvider = serviceProvider;
        Logger = logger;
    }

    public virtual async Task<IVoiceChannel> GetConfiguredProviderAsync()
    {
        var providerCode = await SettingProvider.GetOrNullAsync(SufiComSettingNames.VoiceChannel.ProviderCode);
        if (providerCode.IsNullOrWhiteSpace())
        {
            throw new BusinessException(SufiComDomainErrorCodes.NoProviderConfigured)
                .WithData("TenantId", CurrentTenant.Id);
        }

        if (!await ChannelProviderSettingsHelper.IsEnabledAsync(
                SettingProvider,
                SufiComSettingNames.VoiceChannel.Enabled))
        {
            throw new BusinessException(SufiComDomainErrorCodes.NoProviderConfigured)
                .WithData("TenantId", CurrentTenant.Id);
        }

        var providerTemplate = Registry.GetVoiceProviderByCode(providerCode);
        if (providerTemplate == null)
        {
            throw new BusinessException(SufiComDomainErrorCodes.ProviderNotInstalled)
                .WithData("ProviderCode", providerCode);
        }

        var fields = await providerTemplate.GetRequiredSettingsAsync();
        var settings = await ChannelProviderSettingsHelper.ReadProviderSettingsAsync(
            SettingProvider,
            SufiComSettingNames.VoiceChannel.Setting,
            fields);

        if (!ChannelProviderSettingsHelper.IsComplete(fields, settings))
        {
            throw new BusinessException(SufiComDomainErrorCodes.InvalidProviderConfiguration)
                .WithData("ProviderCode", providerCode);
        }

        var provider = ServiceProvider.GetRequiredService(providerTemplate.GetType()) as IVoiceChannel;
        if (provider == null)
        {
            throw new BusinessException(SufiComDomainErrorCodes.ProviderNotInstalled)
                .WithData("ProviderCode", providerCode)
                .WithData("Message", "Failed to create provider instance from DI");
        }

        provider.Configure(settings);
        return provider;
    }
}
