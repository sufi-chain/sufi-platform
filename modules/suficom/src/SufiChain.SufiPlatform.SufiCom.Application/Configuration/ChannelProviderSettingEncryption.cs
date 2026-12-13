using Volo.Abp.DependencyInjection;
using Volo.Abp.Security.Encryption;

namespace SufiChain.SufiPlatform.SufiCom.Configuration;

/// <summary>
/// Encrypts a secret before it is stored in a setting that is not <c>isEncrypted</c>.
/// Do not call this for SMS or voice <c>ApiKey</c>. Those definitions are <c>isEncrypted</c>,
/// and <c>SettingManager</c> already encrypts them. A second encrypt survives the single decrypt on read.
/// </summary>
public class ChannelProviderSettingEncryption : ITransientDependency
{
    private readonly IStringEncryptionService _stringEncryptionService;

    public ChannelProviderSettingEncryption(IStringEncryptionService stringEncryptionService)
    {
        _stringEncryptionService = stringEncryptionService;
    }

    public virtual string? PrepareSensitiveValueForStorage(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return value;
        }

        if (IsAlreadyEncrypted(value))
        {
            return value;
        }

        return _stringEncryptionService.Encrypt(value);
    }

    protected virtual bool IsAlreadyEncrypted(string value)
    {
        try
        {
            _stringEncryptionService.Decrypt(value);
            return true;
        }
        catch
        {
            return false;
        }
    }
}
