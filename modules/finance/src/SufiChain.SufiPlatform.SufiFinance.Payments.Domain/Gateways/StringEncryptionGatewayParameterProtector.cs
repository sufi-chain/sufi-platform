using System.Security.Cryptography;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Security.Encryption;

namespace SufiChain.SufiPlatform.SufiFinance.Payments;

public class StringEncryptionGatewayParameterProtector : IGatewayParameterProtector, ITransientDependency
{
    private const int MaximumCiphertextLayers = 4;

    private readonly IStringEncryptionService _stringEncryptionService;

    public StringEncryptionGatewayParameterProtector(IStringEncryptionService stringEncryptionService)
    {
        _stringEncryptionService = stringEncryptionService;
    }

    public virtual IReadOnlyDictionary<string, string> Protect(IReadOnlyDictionary<string, string> parameters)
    {
        return parameters.ToDictionary(
            parameter => parameter.Key,
            parameter => _stringEncryptionService.Encrypt(parameter.Value) ?? string.Empty,
            StringComparer.OrdinalIgnoreCase);
    }

    public virtual IReadOnlyDictionary<string, string> Unprotect(IReadOnlyDictionary<string, string> protectedParameters)
    {
        return protectedParameters.ToDictionary(
            parameter => parameter.Key,
            parameter => Unwrap(parameter.Value),
            StringComparer.OrdinalIgnoreCase);
    }

    private string Unwrap(string protectedValue)
    {
        var current = protectedValue ?? string.Empty;
        for (var depth = 0; depth < MaximumCiphertextLayers; depth++)
        {
            if (!TryUnwrapOnce(current, out var plain))
            {
                return current;
            }

            current = plain;
        }

        return current;
    }

    private bool TryUnwrapOnce(string value, out string plain)
    {
        plain = string.Empty;
        if (string.IsNullOrEmpty(value))
        {
            return false;
        }

        try
        {
            var decrypted = _stringEncryptionService.Decrypt(value);
            if (string.IsNullOrEmpty(decrypted))
            {
                return false;
            }

            var reencrypted = _stringEncryptionService.Encrypt(decrypted);
            if (!string.Equals(reencrypted, value, StringComparison.Ordinal))
            {
                return false;
            }

            plain = decrypted;
            return true;
        }
        catch (Exception exception) when (exception is FormatException
            or CryptographicException
            or ArgumentException)
        {
            return false;
        }
    }
}
