using System.Globalization;

namespace SufiChain.SufiPlatform.SufiFinance.Payments;

/// <summary>
/// Browser path after a gateway callback. Failed and expired payments use the
/// result page. The tracking query only selects the server record.
/// </summary>
public static class PaymentReturnUrls
{
    public const string DefaultResultPath = "/panel/portal/finance/payment/result";

    public static string Build(string? publicOrigin, PaymentStatus status, long trackingNumber, string? payerRedirectUri)
    {
        var origin = string.IsNullOrWhiteSpace(publicOrigin) ? string.Empty : publicOrigin.TrimEnd('/');
        var path = status is PaymentStatus.Failed or PaymentStatus.Expired
            ? FailureResultPath(trackingNumber)
            : RelativePath(payerRedirectUri);
        return origin + path;
    }

    public static string FailureResultPath(long trackingNumber)
    {
        if (trackingNumber <= 0)
        {
            return DefaultResultPath;
        }

        return DefaultResultPath
            + "?"
            + SufiFinancePaymentsConsts.ResultTrackingQueryParameter
            + "="
            + trackingNumber.ToString(CultureInfo.InvariantCulture);
    }

    public static string RelativePath(string? payerRedirectUri)
    {
        if (string.IsNullOrWhiteSpace(payerRedirectUri))
        {
            return DefaultResultPath;
        }

        var trimmed = payerRedirectUri.Trim();
        if (!trimmed.StartsWith('/')
            || trimmed.StartsWith("//", StringComparison.Ordinal)
            || trimmed.Contains('\\')
            || trimmed.Contains("://", StringComparison.Ordinal))
        {
            return DefaultResultPath;
        }

        return trimmed;
    }
}
