using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.Extensions.Localization;
using Shouldly;
using SufiChain.SufiPlatform.UI.Localization;
using Volo.Abp.Localization;
using Xunit;

using CultureHelper = Volo.Abp.Localization.CultureHelper;

namespace SufiChain.SufiPlatform.UI.Domain.Shared.Tests;

public class UiDomainSharedLocalizationTests : SufiUiDomainSharedTestBase
{
    private static readonly string[] ProductCultures = ["en", "fa", "ar", "es"];
    private static readonly Regex PlaceholderRegex = new(@"\{[A-Za-z0-9_]+\}|_[A-Z]+_", RegexOptions.Compiled);

    [Fact]
    public void Product_cultures_resolve_framework_and_ui_strings()
    {
        foreach (var culture in ProductCultures)
        {
            using (CultureHelper.Use(CultureInfo.GetCultureInfo(culture)))
            {
                var framework = GetRequiredService<IStringLocalizer<SufiFrameworkResource>>();
                framework["Add"].ResourceNotFound.ShouldBeFalse();
                if (culture != "en")
                {
                    framework["Add"].Value.ShouldNotBe("Add");
                }

                framework["Theme"].Value.ShouldNotBeNullOrWhiteSpace();
                framework["LoginFailed"].ResourceNotFound.ShouldBeFalse();
                framework["LogoutFailed"].ResourceNotFound.ShouldBeFalse();
                framework["Expand"].ResourceNotFound.ShouldBeFalse();
                framework["Collapse"].ResourceNotFound.ShouldBeFalse();
                framework["ToggleMenu"].ResourceNotFound.ShouldBeFalse();
                framework["PinSidebar"].ResourceNotFound.ShouldBeFalse();
                framework["CollapseSidebar"].ResourceNotFound.ShouldBeFalse();
                framework["OpenMainMenu"].ResourceNotFound.ShouldBeFalse();
                framework["LoggingIn"].ResourceNotFound.ShouldBeFalse();
                framework["LoggingOut"].ResourceNotFound.ShouldBeFalse();
                framework["LoggedOut"].ResourceNotFound.ShouldBeFalse();
                framework["LoginFailed"].Value.ShouldNotBeNullOrWhiteSpace();
                framework["LogoutFailed"].Value.ShouldNotBeNullOrWhiteSpace();
                if (culture != "en")
                {
                    framework["LoginFailed"].Value.ShouldNotBe("There was an error logging you in. Please try again.");
                    framework["LogoutFailed"].Value.ShouldNotBe("There was an error logging you out. Please try again.");
                }

                var ui = GetRequiredService<IStringLocalizer<SufiUiResource>>();
                ui["Theme"].Value.ShouldNotBeNullOrWhiteSpace();
                ui["Theme"].ResourceNotFound.ShouldBeFalse();

                var tenants = GetRequiredService<IStringLocalizer<SufiMultiTenancyResource>>();
                tenants["TenantNotFoundMessage"].ResourceNotFound.ShouldBeFalse();
            }
        }
    }

    [Fact]
    public void Persian_tenant_and_theme_strings_are_localized()
    {
        using (CultureHelper.Use(CultureInfo.GetCultureInfo("fa")))
        {
            var tenants = GetRequiredService<IStringLocalizer<SufiMultiTenancyResource>>();
            tenants["TenantNotFoundMessage"].Value.ShouldBe("فضای کاری پیدا نشد!");
            tenants["TenantNotFoundMessage"].Value.ShouldNotBe("Tenant not found!");

            var ui = GetRequiredService<IStringLocalizer<SufiUiResource>>();
            ui["Theme"].Value.ShouldBe("پوسته");
        }
    }

    [Fact]
    public void Arabic_add_is_the_noun_form()
    {
        using (CultureHelper.Use(CultureInfo.GetCultureInfo("ar")))
        {
            var framework = GetRequiredService<IStringLocalizer<SufiFrameworkResource>>();
            framework["Add"].Value.ShouldBe("إضافة");
        }
    }

    [Fact]
    public void Broken_placeholders_and_truncated_exception_strings_are_repaired()
    {
        using (CultureHelper.Use(CultureInfo.GetCultureInfo("sv")))
        {
            var authorization = GetRequiredService<IStringLocalizer<SufiAuthorizationResource>>();
            authorization["Volo.Authorization:010002"].Value.ShouldContain("{PolicyName}");
            authorization["Volo.Authorization:010003"].Value.ShouldContain("{ResourceName}");

            var features = GetRequiredService<IStringLocalizer<SufiFeatureResource>>();
            features["Volo.Feature:010001"].Value.ShouldContain("{FeatureName}");
            features["Volo.Feature:010002"].Value.ShouldContain("{FeatureNames}");

            var ui = GetRequiredService<IStringLocalizer<SufiUiResource>>();
            ui["PagerInfo"].Value.ShouldContain("_END_");
            ui["PagerShowMenuEntries"].Value.ShouldContain("_MENU_");
        }

        using (CultureHelper.Use(CultureInfo.GetCultureInfo("hi")))
        {
            var ui = GetRequiredService<IStringLocalizer<SufiUiResource>>();
            ui["PagerInfo"].Value.ShouldContain("_TOTAL_");
        }

        using (CultureHelper.Use(CultureInfo.GetCultureInfo("hu")))
        {
            var exceptions = GetRequiredService<IStringLocalizer<SufiExceptionHandlingResource>>();
            exceptions["Error"].Value.ShouldBe("Hiba");
            exceptions["invalid_token"].Value.ShouldBe("A token érvénytelen");
        }

        using (CultureHelper.Use(CultureInfo.GetCultureInfo("el")))
        {
            var exceptions = GetRequiredService<IStringLocalizer<SufiExceptionHandlingResource>>();
            exceptions["invalid_token"].Value.ShouldBe("Το token δεν είναι έγκυρο");
        }

        using (CultureHelper.Use(CultureInfo.GetCultureInfo("en-GB")))
        {
            var exceptions = GetRequiredService<IStringLocalizer<SufiExceptionHandlingResource>>();
            exceptions["AbpDbConcurrencyErrorMessage"].ResourceNotFound.ShouldBeFalse();
        }
    }

    [Fact]
    public void Localization_files_keep_culture_names_keys_and_placeholders()
    {
        var localizationRoot = FindLocalizationRoot();
        foreach (var resourceDir in Directory.GetDirectories(localizationRoot))
        {
            var enPath = Path.Combine(resourceDir, "en.json");
            File.Exists(enPath).ShouldBeTrue($"Missing en.json in {resourceDir}");
            var english = ReadTexts(enPath);

            foreach (var file in Directory.GetFiles(resourceDir, "*.json"))
            {
                var fileName = Path.GetFileNameWithoutExtension(file);
                using var document = JsonDocument.Parse(File.ReadAllText(file));
                document.RootElement.GetProperty("culture").GetString().ShouldBe(fileName);

                var texts = ReadTexts(file);
                foreach (var key in english.Keys)
                {
                    if (ProductCultures.Contains(fileName) || fileName == "en")
                    {
                        texts.ContainsKey(key).ShouldBeTrue($"{Path.GetFileName(resourceDir)}/{fileName} is missing {key}");
                    }

                    if (!texts.TryGetValue(key, out var localized))
                    {
                        continue;
                    }

                    PlaceholderTokens(english[key]).ShouldBe(PlaceholderTokens(localized), $"{Path.GetFileName(resourceDir)}/{fileName} {key}");
                }
            }
        }
    }

    [Fact]
    public void Embedded_localization_resources_include_french_files()
    {
        var names = typeof(SufiUiDomainSharedModule).Assembly.GetManifestResourceNames();
        names.ShouldContain(n => n.Contains("SufiFeature", StringComparison.OrdinalIgnoreCase) && n.EndsWith("fr.json", StringComparison.Ordinal));
        names.ShouldContain(n => n.Contains("SufiGlobalFeature", StringComparison.OrdinalIgnoreCase) && n.EndsWith("fr.json", StringComparison.Ordinal));
        names.ShouldNotContain(n => n.EndsWith("FR.json", StringComparison.Ordinal));
    }

    private static string FindLocalizationRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory != null)
        {
            var candidate = Path.Combine(directory.FullName, "framework", "SufiChain.SufiPlatform.UI.Domain.Shared", "Localization");
            if (Directory.Exists(candidate))
            {
                return candidate;
            }

            directory = directory.Parent;
        }

        throw new DirectoryNotFoundException("Could not locate UI.Domain.Shared localization files.");
    }

    private static Dictionary<string, string> ReadTexts(string path)
    {
        using var document = JsonDocument.Parse(File.ReadAllText(path));
        var texts = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var property in document.RootElement.GetProperty("texts").EnumerateObject())
        {
            texts[property.Name] = property.Value.GetString() ?? string.Empty;
        }

        return texts;
    }

    private static string PlaceholderTokens(string value)
    {
        return string.Join(",", PlaceholderRegex.Matches(value).Select(match => match.Value).Distinct().OrderBy(token => token, StringComparer.Ordinal));
    }
}
