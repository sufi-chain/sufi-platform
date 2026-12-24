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
            || !string.IsNullOrEmpty(uri.UserInfo)
            || (!string.IsNullOrEmpty(uri.AbsolutePath) && uri.AbsolutePath != "/")
            || !string.IsNullOrEmpty(uri.Query)
            || !string.IsNullOrEmpty(uri.Fragment)
            || uri.Host.IsNullOrWhiteSpace())
        {
            throw new BusinessException(SufiFinancePaymentsErrorCodes.CallbackUrlNotHttps);
        }

        var loopback = IsLoopbackHost(uri.Host);
        var https = string.Equals(uri.Scheme, Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase);
        var http = string.Equals(uri.Scheme, Uri.UriSchemeHttp, StringComparison.OrdinalIgnoreCase);
        if (loopback)
        {
            if (!https && !http)
            {
                throw new BusinessException(SufiFinancePaymentsErrorCodes.CallbackUrlNotHttps);
            }
        }
        else if (!https || (uri.Port != -1 && uri.Port != 443))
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

        if (loopback)
        {
            var builder = new UriBuilder(uri.Scheme, asciiHost) { Path = string.Empty };
            if (!uri.IsDefaultPort)
            {
                builder.Port = uri.Port;
            }

            return builder.Uri;
        }

        return new UriBuilder(Uri.UriSchemeHttps, asciiHost) { Path = string.Empty }.Uri;
    }

    private static bool IsLoopbackHost(string host) =>
        host.Equals("localhost", StringComparison.OrdinalIgnoreCase)
        || host.Equals("127.0.0.1", StringComparison.OrdinalIgnoreCase)
        || host.Equals("::1", StringComparison.OrdinalIgnoreCase)
        || host.Equals("[::1]", StringComparison.OrdinalIgnoreCase);
}
