namespace SufiChain.SufiPlatform.CLI.Auth;

public interface ILicenseRequester
{
    Task<LicenseRequestResult> RequestAsync(string keyType, string instanceId, CancellationToken cancellationToken = default);
}
