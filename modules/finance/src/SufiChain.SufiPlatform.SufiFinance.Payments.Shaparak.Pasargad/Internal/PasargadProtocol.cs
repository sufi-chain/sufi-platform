using System.Globalization;

namespace SufiChain.SufiPlatform.SufiFinance.Payments.Shaparak.Pasargad.Internal;

internal static class PasargadProtocol
{
    public static long ToRials(decimal amount, string currencyCode)
    {
        var rials = currencyCode.Trim().ToUpperInvariant() switch
        {
            "IRR" => amount,
            "IRT" => amount * 10m,
            _ => throw new InvalidOperationException($"Pasargad does not support currency '{currencyCode}'.")
        };
        if (rials <= 0 || rials != decimal.Truncate(rials) || rials > long.MaxValue)
        {
            throw new InvalidOperationException("Pasargad requires a positive whole-number rial amount.");
        }
        return decimal.ToInt64(rials);
    }

    public static string MessageKey(int code) => code == 0
        ? "Payments:Provider:Pasargad:Succeeded"
        : string.Create(CultureInfo.InvariantCulture, $"Payments:Provider:Pasargad:Error:{code}");
}
