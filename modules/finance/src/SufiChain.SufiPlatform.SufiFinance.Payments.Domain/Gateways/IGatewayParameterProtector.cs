namespace SufiChain.SufiPlatform.SufiFinance.Payments;

public interface IGatewayParameterProtector
{
    IReadOnlyDictionary<string, string> Protect(IReadOnlyDictionary<string, string> parameters);
    IReadOnlyDictionary<string, string> Unprotect(IReadOnlyDictionary<string, string> protectedParameters);
}
