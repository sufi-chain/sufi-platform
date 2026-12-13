using System.Globalization;

namespace SufiChain.SufiPlatform.SufiFinance.Payments.Shaparak.ZarinPal.Internal;

internal static class ZarinPalProtocol
{
    public const int SucceededCode = 100;
    public const int AlreadyVerifiedCode = 101;

    public static long ConvertAmountToRials(decimal amount, string currencyCode)
    {
        var normalizedCurrency = currencyCode.Trim().ToUpperInvariant();
        var rialAmount = normalizedCurrency switch
        {
            "IRR" => amount,
            "IRT" => amount * 10m,
            _ => throw new InvalidOperationException($"ZarinPal does not support currency '{currencyCode}'.")
        };

        if (rialAmount != decimal.Truncate(rialAmount) ||
            rialAmount <= 0 ||
            rialAmount > long.MaxValue)
        {
            throw new InvalidOperationException("ZarinPal requires a positive whole-number amount in Iranian rials.");
        }

        return decimal.ToInt64(rialAmount);
    }

    public static decimal ConvertRialsToPaymentCurrency(long rialAmount, string currencyCode)
    {
        return currencyCode.Trim().ToUpperInvariant() switch
        {
            "IRR" => rialAmount,
            "IRT" when rialAmount % 10 == 0 => rialAmount / 10m,
            "IRT" => throw new InvalidOperationException("The verified rial amount cannot be represented exactly in tomans."),
            _ => throw new InvalidOperationException($"ZarinPal does not support currency '{currencyCode}'.")
        };
    }

    public static string GetMessageKey(int code)
    {
        return code switch
        {
            SucceededCode => "Payments:Provider:ZarinPal:Succeeded",
            AlreadyVerifiedCode => "Payments:Provider:ZarinPal:AlreadyVerified",
            -9 => "Payments:Provider:ZarinPal:ValidationFailed",
            -10 => "Payments:Provider:ZarinPal:MerchantInvalid",
            -11 => "Payments:Provider:ZarinPal:MerchantInactive",
            -14 => "Payments:Provider:ZarinPal:CallbackDomainMismatch",
            -50 => "Payments:Provider:ZarinPal:AmountMismatch",
            -51 => "Payments:Provider:ZarinPal:PaymentFailed",
            -53 => "Payments:Provider:ZarinPal:AuthorityMerchantMismatch",
            -54 => "Payments:Provider:ZarinPal:AuthorityInvalid",
            -55 => "Payments:Provider:ZarinPal:TransactionNotFound",
            -60 => "Payments:Provider:ZarinPal:RefundUnavailable",
            -61 => "Payments:Provider:ZarinPal:AlreadyRefunded",
            -63 => "Payments:Provider:ZarinPal:RefundWindowExpired",
            _ => string.Create(
                CultureInfo.InvariantCulture,
                $"Payments:Provider:ZarinPal:Error:{code}")
        };
    }
}
