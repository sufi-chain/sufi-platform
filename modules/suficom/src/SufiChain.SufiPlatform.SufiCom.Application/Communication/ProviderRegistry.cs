using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Extensions.Logging;
using SufiChain.SufiPlatform.SufiCom.Channels;
using Volo.Abp;
using Volo.Abp.DependencyInjection;

namespace SufiChain.SufiPlatform.SufiCom.Communication;

/// <summary>
/// Provider registry - auto-discovers all ISmsChannel and IVoiceChannel implementations.
/// </summary>
public class ProviderRegistry : ISingletonDependency
{
    private readonly IEnumerable<ISmsChannel> _smsProviders;
    private readonly IEnumerable<IVoiceChannel> _voiceCallProviders;
    private readonly ILogger<ProviderRegistry> _logger;

    public ProviderRegistry(
        IEnumerable<ISmsChannel> smsProviders,
        IEnumerable<IVoiceChannel> voiceCallProviders,
        ILogger<ProviderRegistry> logger)
    {
        _smsProviders = smsProviders;
        _voiceCallProviders = voiceCallProviders;
        _logger = logger;

        _logger.LogInformation(
            "ProviderRegistry initialized with {SmsCount} SMS providers and {VoiceCount} voice providers",
            _smsProviders.Count(),
            _voiceCallProviders.Count());
    }

    public ISmsChannel? GetSmsProviderByCode(string providerCode)
    {
        return _smsProviders.FirstOrDefault(provider =>
            provider.ProviderCode.Equals(providerCode, StringComparison.OrdinalIgnoreCase));
    }

    public List<ISmsChannel> GetAllSmsProviders()
    {
        return _smsProviders.ToList();
    }

    public IVoiceChannel? GetVoiceProviderByCode(string providerCode)
    {
        return _voiceCallProviders.FirstOrDefault(provider =>
            provider.ProviderCode.Equals(providerCode, StringComparison.OrdinalIgnoreCase));
    }

    public List<IVoiceChannel> GetAllVoiceProviders()
    {
        return _voiceCallProviders.ToList();
    }
}
