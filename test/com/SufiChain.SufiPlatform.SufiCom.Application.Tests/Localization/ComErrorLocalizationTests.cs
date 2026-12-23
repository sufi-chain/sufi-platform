using System;
using System.IO;
using System.Linq;
using System.Reflection;
using Shouldly;
using SufiChain.SufiPlatform.SufiCom;
using Xunit;

namespace SufiChain.SufiPlatform.SufiCom.Application.Tests.Localization;

public class ComErrorLocalizationTests
{
    [Theory]
    [InlineData("en")]
    [InlineData("fa")]
    [InlineData("ar")]
    [InlineData("es")]
    public void Every_domain_error_code_has_a_SufiCom_localization_key(string culture)
    {
        var json = ReadLocalization(culture);
        var codes = typeof(SufiComDomainErrorCodes)
            .GetFields(BindingFlags.Public | BindingFlags.Static)
            .Where(field => field.FieldType == typeof(string) && field.Name != nameof(SufiComDomainErrorCodes.Namespace))
            .Select(field => (string)field.GetRawConstantValue()!)
            .ToArray();

        codes.ShouldNotBeEmpty();
        foreach (var code in codes)
        {
            json.ShouldContain("\"" + code + "\"");
        }
    }

    private static string ReadLocalization(string culture)
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory != null)
        {
            var candidate = Path.Combine(
                directory.FullName,
                "modules",
                "com",
                "src",
                "SufiChain.SufiPlatform.SufiCom.Domain.Shared",
                "Localization",
                "SufiCom",
                culture + ".json");
            if (File.Exists(candidate))
            {
                return File.ReadAllText(candidate);
            }

            directory = directory.Parent;
        }

        throw new FileNotFoundException(culture + ".json");
    }
}
