using System.IO;
using System.Text.Json;
using Shouldly;
using Xunit;

namespace SufiChain.SufiPlatform.SufiFinance.Payments.Tests;

public class PaymentResultLocalizationTests
{
    private static readonly string[] Locales = ["en", "fa", "ar", "es"];

    [Theory]
    [InlineData("PaymentStatus:Failed")]
    [InlineData("PaymentStatus:Expired")]
    [InlineData("PaymentStatus:Completed")]
    [InlineData("Payments:Provider:ZarinPal:CallbackRejected")]
    [InlineData("Payments:Provider:ZarinPal:AuthorityMismatch")]
    [InlineData("Payments:Provider:ZarinPal:AmountMismatch")]
    public void Result_page_failure_text_is_localized(string key)
    {
        foreach (var locale in Locales)
        {
            var values = ReadLocale(locale);
            values.ContainsKey(key).ShouldBeTrue($"{locale} is missing {key}");
            string.IsNullOrWhiteSpace(values[key].GetString()).ShouldBeFalse($"{locale} has an empty {key}");
        }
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
