using System.Globalization;
using Microsoft.Extensions.Configuration;
using Volo.Abp;

namespace SufiChain.SufiPlatform.SufiFinance.Payments;

public static class PaymentCallbackUrls
{
    public static void EnsureHttpsBase(IConfiguration configuration)
    {
        _ = RequireConfigHttpsBase(configuration);
    }

    public const string DefaultResultPath = PaymentReturnUrls.DefaultResultPath;

    public static string Build(string publicOrigin, string providerKey, string callbackToken)
    {
        var baseOrigin = ValidatePublicOrigin(publicOrigin);
        return $"{baseOrigin}/api/finance/payments/callback/{Uri.EscapeDataString(providerKey)}/{callbackToken}";
    }

    public static string BuildResultRedirectUrl(string publicOrigin, string? payerRedirectUri)
    {
        var baseOrigin = ValidatePublicOrigin(publicOrigin);
        var path = PaymentRequest.NormalizeRelativeRedirectUri(payerRedirectUri) ?? DefaultResultPath;
        return baseOrigin + path;
    }

    public static string Build(IConfiguration configuration, string providerKey, string callbackToken)
    {
        return Build(RequireConfigHttpsBase(configuration).ToString().TrimEnd('/'), providerKey, callbackToken);
    }

    public static string RequireConfigHttpsBaseString(IConfiguration configuration)
    {
        return RequireConfigHttpsBase(configuration).ToString().TrimEnd('/');
    }

    public static string ValidatePublicOrigin(string origin)
    {
        return NormalizePublicOrigin(origin).ToString().TrimEnd('/');
    }

    private static Uri RequireConfigHttpsBase(IConfiguration configuration)
    {
        var selfUrl = configuration["SufiFinance:Payments:PublicCallbackBaseUrl"]
            ?? configuration["App:SelfUrl"];
        return NormalizePublicOrigin(selfUrl);
    }

    private static Uri NormalizePublicOrigin(string? origin)
    {
        if (origin.IsNullOrWhiteSpace()
            || !Uri.TryCreate(origin.Trim(), UriKind.Absolute, out var uri)
            || !string.Equals(uri.Scheme, Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase)
            || !string.IsNullOrEmpty(uri.UserInfo)
            || (uri.Port != -1 && uri.Port != 443)
            || (!string.IsNullOrEmpty(uri.AbsolutePath) && uri.AbsolutePath != "/")
            || !string.IsNullOrEmpty(uri.Query)
            || !string.IsNullOrEmpty(uri.Fragment)
            || uri.Host.IsNullOrWhiteSpace())
        {
            throw new BusinessException(SufiFinancePaymentsErrorCodes.CallbackUrlNotHttps);
        }

        string asciiHost;
        try
        {
            asciiHost = new IdnMapping().GetAscii(uri.Host);
        }
        catch (ArgumentException)
        {
            throw new BusinessException(SufiFinancePaymentsErrorCodes.CallbackUrlNotHttps);
        }

        return new UriBuilder(Uri.UriSchemeHttps, asciiHost) { Path = string.Empty }.Uri;
    }
}
