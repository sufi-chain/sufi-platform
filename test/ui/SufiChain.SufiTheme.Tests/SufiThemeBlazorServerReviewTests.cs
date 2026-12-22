using Shouldly;
using Xunit;

namespace SufiChain.SufiTheme.Tests;

public class SufiThemeBlazorServerReviewTests
{
    [Fact]
    public void Server_toolbar_user_menu_uses_localized_sign_in_and_logout()
    {
        var source = ReadServerFile("Themes/SufiTheme/Toolbar/UserMenuComponent.razor");
        source.ShouldContain("L[\"Logout\"]");
        source.ShouldContain("L[\"SignIn\"]");
        source.ShouldNotContain(">Login<");
        source.ShouldNotContain("Logout\r\n");
        source.ShouldNotContain("Logout\n");
    }

    [Fact]
    public void Server_language_switch_does_not_default_a_missing_culture_to_persian()
    {
        var source = ReadServerFile("Themes/SufiTheme/Toolbar/LanguageSwitchComponent.razor");
        source.ShouldContain("CultureInfo.CurrentUICulture.Name");
        source.ShouldNotContain("language.CultureName ?? \"fa\"");
    }

    [Fact]
    public void Server_permission_checker_uses_the_batch_grant_api()
    {
        var source = ReadServerFile("Authorization/SufiThemeAuthorizationPermissionChecker.cs");
        source.ShouldContain("IsGrantedAsync(names)");
        source.ShouldContain("PermissionGrantResult.Granted");
    }

    [Fact]
    public void Server_fody_weaver_does_not_capture_the_synchronization_context()
    {
        ReadServerFile("FodyWeavers.xml").ShouldContain("ContinueOnCapturedContext=\"false\"");
    }

    private static string ReadServerFile(string relative)
    {
        return File.ReadAllText(ThemeCssFiles.Find("framework/SufiChain.SufiTheme.Blazor.Server/" + relative));
    }
}
