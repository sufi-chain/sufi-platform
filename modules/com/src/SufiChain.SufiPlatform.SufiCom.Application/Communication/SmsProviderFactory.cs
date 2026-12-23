using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using SufiChain.SufiPlatform.Application.Services;
using SufiChain.SufiPlatform.SufiCom.Channels;
using SufiChain.SufiPlatform.SufiCom.Configuration;
using SufiChain.SufiPlatform.SufiCom.Settings;
using Volo.Abp;

namespace SufiChain.SufiPlatform.SufiCom.Communication;

[RemoteService(false)]
public class SmsProviderFactory : SufiApplicationService
{
    protected ProviderRegistry Registry { get; }
    new IServiceProvider ServiceProvider { get; }
    new ILogger<SmsProviderFactory> Logger { get; }

    public SmsProviderFactory(
        ProviderRegistry registry,
        IServiceProvider serviceProvider,
        ILogger<SmsProviderFactory> logger)
    {
        Registry = registry;
        ServiceProvider = serviceProvider;
        Logger = logger;
    }

    public virtual async Task<ISmsChannel> GetConfiguredProviderAsync()
    {
        var resolved = await TryGetConfiguredProviderAsync();
        if (resolved.Provider != null)
        {
            return resolved.Provider;
        }

        throw new BusinessException(resolved.ErrorCode ?? SufiComDomainErrorCodes.NoProviderConfigured)
            .WithData("ProviderCode", resolved.ConfiguredProviderCode ?? string.Empty)
            .WithData("TenantId", CurrentTenant.Id);
    }

    /// <summary>
    /// Resolves the configured SMS provider without throwing. Used by OTP so a missing commercial
    /// module (or empty setting) becomes an audited failure instead of an exception.
    /// </summary>
    public virtual async Task<SmsProviderResolveResult> TryGetConfiguredProviderAsync()
    {
        var providerCode = await SettingProvider.GetOrNullAsync(SufiComSettingNames.SmsChannel.ProviderCode);
        if (providerCode.IsNullOrWhiteSpace())
        {
            return SmsProviderResolveResult.Failed(null, SufiComDomainErrorCodes.NoProviderConfigured);
        }

        if (!await ChannelProviderSettingsHelper.IsEnabledAsync(
                SettingProvider,
                SufiComSettingNames.SmsChannel.Enabled))
        {
            return SmsProviderResolveResult.Failed(providerCode, SufiComDomainErrorCodes.NoProviderConfigured);
        }

        var providerTemplate = Registry.GetSmsProviderByCode(providerCode);
        if (providerTemplate == null)
        {
            return SmsProviderResolveResult.Failed(providerCode, SufiComDomainErrorCodes.ProviderNotInstalled);
        }

        var fields = await providerTemplate.GetRequiredSettingsAsync();
        var settings = await ChannelProviderSettingsHelper.ReadProviderSettingsAsync(
            SettingProvider,
            SufiComSettingNames.SmsChannel.Setting,
            fields);

        if (!ChannelProviderSettingsHelper.IsComplete(fields, settings))
        {
            return SmsProviderResolveResult.Failed(providerCode, SufiComDomainErrorCodes.InvalidProviderConfiguration);
        }

        var provider = ServiceProvider.GetRequiredService(providerTemplate.GetType()) as ISmsChannel;
        if (provider == null)
        {
            return SmsProviderResolveResult.Failed(providerCode, SufiComDomainErrorCodes.ProviderNotInstalled);
        }

        provider.Configure(settings);
        return SmsProviderResolveResult.Ok(provider, providerCode);
    }
}

public sealed class SmsProviderResolveResult
{
    public ISmsChannel? Provider { get; private init; }

    public string? ConfiguredProviderCode { get; private init; }

    public string? ErrorCode { get; private init; }

    public static SmsProviderResolveResult Ok(ISmsChannel provider, string providerCode) => new()
    {
        Provider = provider,
        ConfiguredProviderCode = providerCode
    };

    public static SmsProviderResolveResult Failed(string? providerCode, string errorCode) => new()
    {
        ConfiguredProviderCode = providerCode,
        ErrorCode = errorCode
    };
}
