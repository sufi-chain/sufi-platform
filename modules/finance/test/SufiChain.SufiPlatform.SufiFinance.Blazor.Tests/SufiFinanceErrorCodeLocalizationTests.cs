using System.Reflection;
using System.Text.Json;
using Shouldly;
using Xunit;

namespace SufiChain.SufiPlatform.SufiFinance.Blazor.Tests;

/// <summary>
/// FIN-01: a duplicate currency code must show a localized message, not the raw
/// <c>SufiFinance:CurrencyCodeAlreadyExists</c> key. The same rule covers every
/// <see cref="SufiFinanceErrorCodes"/> constant.
/// </summary>
public class SufiFinanceErrorCodeLocalizationTests
{
    [Theory]
    [InlineData("en")]
    [InlineData("fa")]
    [InlineData("ar")]
    [InlineData("es")]
    public void Every_error_code_has_a_localization_entry(string culture)
    {
        var assembly = typeof(SufiFinanceErrorCodes).Assembly;
        var resource = assembly.GetManifestResourceNames()
            .Single(name => name.EndsWith($"Localization.SufiFinance.{culture}.json", StringComparison.OrdinalIgnoreCase));
        using var stream = assembly.GetManifestResourceStream(resource)!;
        using var document = JsonDocument.Parse(stream);
        var texts = document.RootElement.GetProperty("texts");

        var codes = typeof(SufiFinanceErrorCodes)
            .GetFields(BindingFlags.Public | BindingFlags.Static)
            .Where(field => field.FieldType == typeof(string) && field.Name != nameof(SufiFinanceErrorCodes.Namespace))
            .Select(field => (string)field.GetValue(null)!);

        foreach (var code in codes)
        {
            texts.TryGetProperty(code, out var text).ShouldBeTrue($"{culture} misses {code}");
            text.GetString().ShouldNotBeNullOrWhiteSpace();
        }
    }
}
