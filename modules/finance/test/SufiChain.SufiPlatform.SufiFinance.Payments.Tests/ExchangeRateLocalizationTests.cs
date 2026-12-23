using System.Text.Json;
using System.IO;
using Shouldly;
using Xunit;

namespace SufiChain.SufiPlatform.SufiFinance.Payments.Tests;

/// <summary>
/// sufi-chain#408 (QA 408-1): the exchange-rate admin grid gained a "last updated" column and now renders the
/// rate through <c>ExchangeRateDisplay</c>. Every shipped locale must carry the new key, or the page falls back
/// to the raw resource key.
/// </summary>
public class ExchangeRateLocalizationTests
{
    private static readonly string[] Locales = ["en", "fa", "ar", "es"];

    [Theory]
    [InlineData("ExchangeRates:LastUpdated")]
    [InlineData("ExchangeRates:Rate")]
    [InlineData("ExchangeRates:ObservedAt")]
    public void Every_locale_defines_the_exchange_rate_admin_keys(string key)
    {
        foreach (var locale in Locales)
        {
            var values = ReadLocale(locale);

            values.ContainsKey(key).ShouldBeTrue($"{locale} is missing {key}");
            string.IsNullOrWhiteSpace(values[key].GetString()).ShouldBeFalse($"{locale} has an empty {key}");
        }
    }

    [Theory]
    [InlineData("en", "SufiFinance.ExchangeRates:RateNotFound", "No exchange rate is set for {FromCurrency}/{ToCurrency}.")]
    [InlineData("fa", "SufiFinance.ExchangeRates:RateNotFound", "نرخ تبدیل {FromCurrency}/{ToCurrency} تنظیم نشده است.")]
    [InlineData("ar", "SufiFinance.ExchangeRates:RateNotFound", "لا يوجد سعر صرف للزوج {FromCurrency}/{ToCurrency}.")]
    [InlineData("es", "SufiFinance.ExchangeRates:RateNotFound", "No hay un tipo de cambio para {FromCurrency}/{ToCurrency}.")]
    [InlineData("en", "SufiFinance.ExchangeRates:RateStale", "The {FromCurrency}/{ToCurrency} exchange rate has expired.")]
    [InlineData("fa", "SufiFinance.ExchangeRates:RateStale", "نرخ تبدیل {FromCurrency}/{ToCurrency} منقضی شده است.")]
    [InlineData("ar", "SufiFinance.ExchangeRates:RateStale", "انتهت صلاحية سعر صرف {FromCurrency}/{ToCurrency}.")]
    [InlineData("es", "SufiFinance.ExchangeRates:RateStale", "El tipo de cambio {FromCurrency}/{ToCurrency} ha caducado.")]
    public void Quote_errors_name_the_pair_in_every_culture(string culture, string key, string expected)
    {
        ReadLocale(culture)[key].GetString().ShouldBe(expected);
    }

    [Fact]
    public void The_persian_last_updated_text_uses_a_non_breaking_zwnj_form()
    {
        var values = ReadLocale("fa");

        // «آخرین به‌روزرسانی» keeps the ZWNJ so the compound renders correctly in Persian.
        values["ExchangeRates:LastUpdated"].GetString()!.ShouldContain("\u200c");
    }

    private static Dictionary<string, JsonElement> ReadLocale(string locale)
    {
        var path = FindRepoFile(
            $"modules/finance/src/SufiChain.SufiPlatform.SufiFinance.Domain.Shared/Localization/SufiFinance/{locale}.json");
        using var document = JsonDocument.Parse(File.ReadAllText(path));
        return document.RootElement.GetProperty("texts")
            .EnumerateObject()
            .ToDictionary(property => property.Name, property => property.Value.Clone(), StringComparer.Ordinal);
    }

    private static string FindRepoFile(string relativePath)
    {
        for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir != null; dir = dir.Parent)
        {
            var candidate = Path.Combine(dir.FullName, relativePath);
            if (File.Exists(candidate))
            {
                return candidate;
            }
        }

        throw new FileNotFoundException(relativePath);
    }
}
