namespace SufiChain.SufiPlatform.SufiFinance.Payments.Shaparak.Saman.Internal;

internal static class SamanProtocol
{
    public static long ToRials(decimal amount, string currencyCode)
    {
        var value = currencyCode.Trim().ToUpperInvariant() switch
        {
            "IRR" => amount,
            "IRT" => amount * 10m,
            _ => throw new InvalidOperationException($"Saman does not support currency '{currencyCode}'.")
        };
        if (value <= 0 || value != decimal.Truncate(value) || value > long.MaxValue)
        {
            throw new InvalidOperationException("Saman requires a positive whole-number amount in Iranian rials.");
        }
        return decimal.ToInt64(value);
    }

    public static decimal FromRials(long amount, string currencyCode) =>
        currencyCode.Trim().ToUpperInvariant() switch
        {
            "IRR" => amount,
            "IRT" when amount % 10 == 0 => amount / 10m,
            "IRT" => throw new InvalidOperationException("The verified rial amount cannot be represented exactly in tomans."),
            _ => throw new InvalidOperationException($"Saman does not support currency '{currencyCode}'.")
        };

    public static string MessageKey(string? code) => $"Payments:Provider:Saman:Code:{code ?? "UNKNOWN"}";
}
