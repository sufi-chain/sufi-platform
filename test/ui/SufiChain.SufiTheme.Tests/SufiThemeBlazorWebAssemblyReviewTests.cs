using System.Text.Json;
using Shouldly;
using Xunit;

namespace SufiChain.SufiTheme.Tests;

public class SufiThemeBlazorWebAssemblyReviewTests
{
    [Fact]
    public void Wasm_authentication_page_localizes_status_and_failure_text()
    {
        var source = ReadWasmFile("Pages/Authentication.razor");
        source.ShouldContain("L[\"LoggingIn\"]");
        source.ShouldContain("L[\"LoggingOut\"]");
        source.ShouldContain("L[\"LoggedOut\"]");
        source.ShouldContain("L[\"LoginFailed\"]");
        source.ShouldContain("L[\"LogoutFailed\"]");
        source.ShouldNotContain("Logging in...");
        source.ShouldNotContain("You have been logged out successfully.");
    }

    [Fact]
    public void Wasm_user_menu_uses_localized_labels_and_login_redirect()
    {
        var source = ReadWasmFile("Themes/SufiTheme/Toolbar/UserMenuComponent.razor");
        source.ShouldContain("L[\"Logout\"]");
        source.ShouldContain("L[\"SignIn\"]");
        source.ShouldContain("NavigateToLogin(AuthenticationOptions.Value.LoginUrl)");
        source.ShouldContain("NavigateToLogout(AuthenticationOptions.Value.LogoutUrl)");
    }

    [Fact]
    public void Wasm_redirect_uses_configured_login_url()
    {
        ReadWasmFile("Themes/SufiTheme/WebAssemblyRedirectToLogin.razor")
            .ShouldContain("NavigateToLogin(AuthenticationOptions.Value.LoginUrl)");
        ReadWasmFile("SufiThemeBlazorWebAssemblyModule.cs")
            .ShouldContain("options.LoginUrl = \"Account/Login\"");
    }

    [Fact]
    public void Product_cultures_translate_wasm_authentication_status_keys()
    {
        string[] keys = ["LoggingIn", "LoggingOut", "LoggedOut"];
        foreach (var culture in new[] { "en", "fa", "ar", "es" })
        {
            var texts = LoadTexts(culture + ".json");
            foreach (var key in keys)
            {
                texts[key].ShouldNotBeNullOrWhiteSpace(culture + " " + key);
            }
        }

        foreach (var key in keys)
        {
            LoadTexts("fa.json")[key].ShouldNotBe(LoadTexts("en.json")[key]);
            LoadTexts("ar.json")[key].ShouldNotBe(LoadTexts("en.json")[key]);
            LoadTexts("es.json")[key].ShouldNotBe(LoadTexts("en.json")[key]);
        }
    }

    [Fact]
    public void Wasm_and_bundling_fody_weavers_do_not_capture_the_synchronization_context()
    {
        ReadWasmFile("FodyWeavers.xml").ShouldContain("ContinueOnCapturedContext=\"false\"");
        File.ReadAllText(ThemeCssFiles.Find("framework/SufiChain.SufiTheme.Blazor.WebAssembly.Bundling/FodyWeavers.xml"))
            .ShouldContain("ContinueOnCapturedContext=\"false\"");
    }

    private static string ReadWasmFile(string relative)
    {
        return File.ReadAllText(ThemeCssFiles.Find("framework/SufiChain.SufiTheme.Blazor.WebAssembly/" + relative));
    }

    private static Dictionary<string, string> LoadTexts(string fileName)
    {
        var path = ThemeCssFiles.Find(
            Path.Combine(
                "framework",
                "SufiChain.SufiPlatform.UI.Domain.Shared",
                "Localization",
                "SufiFramework",
                fileName));
        using var document = JsonDocument.Parse(File.ReadAllText(path));
        var texts = document.RootElement.GetProperty("texts");
        var map = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var property in texts.EnumerateObject())
        {
            map[property.Name] = property.Value.GetString() ?? string.Empty;
        }

        return map;
    }
}
