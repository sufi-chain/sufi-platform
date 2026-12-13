using Volo.Abp.DependencyInjection;
using Volo.Abp.Security.Encryption;

namespace SufiChain.SufiPlatform.SufiFinance.ExchangeRates;

public interface IExchangeProviderSettingProtector
{
    Dictionary<string, string> Protect(IReadOnlyDictionary<string, string> settings);
    Dictionary<string, string> Unprotect(IReadOnlyDictionary<string, string> protectedSettings);
}

public class ExchangeProviderSettingProtector : IExchangeProviderSettingProtector, ITransientDependency
{
    private readonly IStringEncryptionService _stringEncryptionService;

    public ExchangeProviderSettingProtector(IStringEncryptionService stringEncryptionService)
    {
        _stringEncryptionService = stringEncryptionService;
    }

    public virtual Dictionary<string, string> Protect(IReadOnlyDictionary<string, string> settings)
    {
        return settings.ToDictionary(
            setting => setting.Key,
            setting => _stringEncryptionService.Encrypt(setting.Value) ?? string.Empty,
            StringComparer.OrdinalIgnoreCase);
    }

    public virtual Dictionary<string, string> Unprotect(IReadOnlyDictionary<string, string> protectedSettings)
    {
        return protectedSettings.ToDictionary(
            setting => setting.Key,
            setting => _stringEncryptionService.Decrypt(setting.Value) ?? string.Empty,
            StringComparer.OrdinalIgnoreCase);
    }
}
