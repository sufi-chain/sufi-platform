using System.Text.Json;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;
using SufiChain.SufiPlatform.UI.Blazor.WebAssembly.Components;
using Xunit;

namespace SufiChain.SufiPlatform.UI.Blazor.Tests;

public class UiBlazorWebAssemblyReviewTests : BunitContext
{
    [Fact]
    public void RedirectToLogin_navigates_to_the_wasm_authentication_login_path()
    {
        var navigation = ((IServiceProvider)Services).GetRequiredService<NavigationManager>();
        navigation.NavigateTo("panel/dashboard");

        Render<RedirectToLogin>();

        navigation.Uri.ShouldContain("authentication/login");

        var source = File.ReadAllText(FindFile(
            Path.Combine(
                "framework",
                "SufiChain.SufiPlatform.UI.Blazor.WebAssembly",
                "Components",
                "RedirectToLogin.razor")));
        source.ShouldContain("NavigateToLogin(\"authentication/login\")");
    }

    [Fact]
    public void AuthenticationRedirect_uses_localized_login_and_logout_failure_text()
    {
        var source = File.ReadAllText(FindFile(
            Path.Combine(
                "framework",
                "SufiChain.SufiPlatform.UI.Blazor.WebAssembly",
                "Components",
                "AuthenticationRedirect.razor")));

        source.ShouldContain("L[\"LoginFailed\"]");
        source.ShouldContain("L[\"LogoutFailed\"]");
        source.ShouldNotContain("There was an error logging you in");
        source.ShouldNotContain("There was an error logging you out");
        source.ShouldContain("role=\"alert\"");
    }

    [Fact]
    public void Product_cultures_translate_wasm_authentication_failure_keys()
    {
        foreach (var culture in new[] { "en", "fa", "ar", "es" })
        {
            var texts = LoadTexts(culture + ".json");
            texts["LoginFailed"].ShouldNotBeNullOrWhiteSpace(culture);
            texts["LogoutFailed"].ShouldNotBeNullOrWhiteSpace(culture);
        }

        LoadTexts("fa.json")["LoginFailed"].ShouldNotBe(LoadTexts("en.json")["LoginFailed"]);
        LoadTexts("ar.json")["LogoutFailed"].ShouldNotBe(LoadTexts("en.json")["LogoutFailed"]);
        LoadTexts("es.json")["LoginFailed"].ShouldNotBe(LoadTexts("en.json")["LoginFailed"]);
    }

    private static Dictionary<string, string> LoadTexts(string fileName)
    {
        var path = FindFile(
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

    private static string FindFile(string relativePath)
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null)
        {
            var candidate = Path.Combine(dir.FullName, relativePath);
            if (File.Exists(candidate))
            {
                return candidate;
            }

            candidate = Path.Combine(dir.FullName, "sufi-platform", relativePath);
            if (File.Exists(candidate))
            {
                return candidate;
            }

            dir = dir.Parent;
        }

        throw new FileNotFoundException(relativePath);
    }
}
