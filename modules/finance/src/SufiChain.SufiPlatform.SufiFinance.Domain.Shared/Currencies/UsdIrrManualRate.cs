using System.Globalization;

namespace SufiChain.SufiPlatform.SufiFinance.Currencies;

/// <summary>
/// Host manual USD rate for IRR settlement (sufi-chain#408).
/// One credit is one USD. IRR invoices convert at payment with this rate.
/// An unset rate is empty. Ten toman equal one rial unit of ten, so IRT is the IRR rate divided by ten.
/// </summary>
public static class UsdIrrManualRate
{
    public static decimal? ParseIrrPerUsd(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
        {
            return null;
        }

        if (!decimal.TryParse(raw.Trim(), NumberStyles.Number, CultureInfo.InvariantCulture, out var rate) || rate <= 0m)
        {
            return null;
        }

        return rate;
    }

    public static string Format(decimal rate) => rate.ToString("0.########", CultureInfo.InvariantCulture);

    /// <summary>
    /// Quotes <paramref name="irrPerUsd"/> for a USD source. IRR returns the rate. IRT returns the rate divided by ten.
    /// Any other pair returns null so the caller can use the exchange-rate table.
    /// </summary>
    public static decimal? Quote(decimal? irrPerUsd, string fromCurrency, string toCurrency)
    {
        if (irrPerUsd is not > 0m)
        {
            return null;
        }

        var from = fromCurrency.Trim().ToUpperInvariant();
        var to = toCurrency.Trim().ToUpperInvariant();
        if (!string.Equals(from, SufiFinanceCurrencyCodes.Usd, StringComparison.Ordinal))
        {
            return null;
        }

        if (string.Equals(to, SufiFinanceCurrencyCodes.Irr, StringComparison.Ordinal))
        {
            return irrPerUsd;
        }

        if (string.Equals(to, SufiFinanceCurrencyCodes.Irt, StringComparison.Ordinal))
        {
            return irrPerUsd.Value / 10m;
        }

        return null;
    }
}
