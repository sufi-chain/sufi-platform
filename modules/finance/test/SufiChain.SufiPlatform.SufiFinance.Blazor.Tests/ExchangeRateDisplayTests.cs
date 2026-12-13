using System.Globalization;
using Shouldly;
using SufiChain.SufiPlatform.SufiFinance.ExchangeRates.Blazor;
using Xunit;

namespace SufiChain.SufiPlatform.SufiFinance.Blazor.Tests;

/// <summary>
/// sufi-chain#408 (QA 408-1): rates are stored with 18 decimals (600000.000000000000000000) and the grid used
/// to print all of them. These tests pin the readable formatting and the localized manual provider name.
/// </summary>
public class ExchangeRateDisplayTests
{
    [Fact]
    public void Format_rate_hides_the_18_decimal_storage_precision()
    {
        var previous = CultureInfo.CurrentCulture;
        CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
        try
        {
            ExchangeRateDisplay.FormatRate(600_000.000000000000000000m).ShouldBe("600,000");
            ExchangeRateDisplay.FormatRate(0.900000000000000000m).ShouldBe("0.9");
        }
        finally
        {
            CultureInfo.CurrentCulture = previous;
        }
    }

    [Fact]
    public void Format_rate_keeps_up_to_six_fraction_digits()
    {
        var previous = CultureInfo.CurrentCulture;
        CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
        try
        {
            ExchangeRateDisplay.FormatRate(1.23456789m).ShouldBe("1.234568");
            ExchangeRateDisplay.FormatRate(7.77m).ShouldBe("7.77");
        }
        finally
        {
            CultureInfo.CurrentCulture = previous;
        }
    }

    [Fact]
    public void FormatRate_7_77_Fa_En()
    {
        var previous = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
            ExchangeRateDisplay.FormatRate(7.77m).ShouldBe("7.77");
            var fa = CultureInfo.GetCultureInfo("fa-IR");
            CultureInfo.CurrentCulture = fa;
            var formatted = ExchangeRateDisplay.FormatRate(7.77m);
            decimal.Parse(formatted, NumberStyles.Number, fa).ShouldBe(7.77m);
        }
        finally
        {
            CultureInfo.CurrentCulture = previous;
        }
    }

    [Theory]
    [InlineData("manual", true)]
    [InlineData("MANUAL", true)]
    [InlineData("  manual  ", true)]
    [InlineData("provider", false)]
    [InlineData("", false)]
    [InlineData(null, false)]
    public void Manual_provider_key_is_recognised_case_insensitively(string? providerKey, bool expected)
    {
        ExchangeRateDisplay.IsManualProvider(providerKey).ShouldBe(expected);
    }
}
