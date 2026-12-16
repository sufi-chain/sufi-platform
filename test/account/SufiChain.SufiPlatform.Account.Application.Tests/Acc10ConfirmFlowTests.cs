using Shouldly;
using SufiChain.SufiPlatform.SufiCom.Email;
using Xunit;

namespace SufiChain.SufiPlatform.Account;

public class Acc10ConfirmFlowTests
{
    [Theory]
    [InlineData("SufiAPP", "Account", "SufiAPP")]
    [InlineData("Application", "Account", EmailSenderBase.ProductFromDisplayName)]
    [InlineData("  Application  ", "Account", EmailSenderBase.ProductFromDisplayName)]
    [InlineData("", "Account", EmailSenderBase.ProductFromDisplayName)]
    [InlineData(null, null, EmailSenderBase.ProductFromDisplayName)]
    [InlineData("Northwind", null, "Northwind")]
    public void CombineDisplayName_uses_brand_and_drops_the_feature_suffix(
        string? application,
        string? feature,
        string expected)
    {
        EmailSenderBase.CombineDisplayName(application, feature).ShouldBe(expected);
    }

    [Fact]
    public void Register_goes_to_the_check_email_page_when_confirmation_is_required()
    {
        var source = Read("modules/account/src/SufiChain.SufiPlatform.Account.Blazor/Pages/Register.razor.cs");
        source.ShouldContain("/account/email-confirmation-sent");
        source.ShouldContain("RequiresEmailConfirmationBeforeSignInAsync");
    }

    [Fact]
    public void Confirm_email_success_keeps_the_notice_on_login_and_the_panel()
    {
        var confirm = Read("modules/account/src/SufiChain.SufiPlatform.Account.Blazor/Pages/ConfirmEmail.razor.cs");
        var login = Read("modules/account/src/SufiChain.SufiPlatform.Account.Blazor/Pages/Login.razor");
        confirm.ShouldContain("emailConfirmed=true");
        login.ShouldContain("EmailConfirmed");
        login.ShouldContain("ConfirmEmailSuccess");
    }

    [Fact]
    public void Profile_shows_confirmation_status_and_a_captcha_resend()
    {
        var markup = Read("modules/account/src/SufiChain.SufiPlatform.Account.Blazor/Components/Profile/ProfileSettings.razor");
        var code = Read("modules/account/src/SufiChain.SufiPlatform.Account.Blazor/Components/Profile/ProfileSettings.razor.cs");
        markup.ShouldContain("EmailConfirmed");
        markup.ShouldContain("ResendConfirmationEmail");
        markup.ShouldContain("CaptchaPurpose.EmailConfirmationResend");
        code.ShouldContain("SendEmailConfirmationTokenAsync");
    }

    [Fact]
    public void Profile_map_includes_email_confirmed()
    {
        var source = Read("modules/account/src/SufiChain.SufiPlatform.Account.Application/ProfileAppService.cs");
        source.ShouldContain("EmailConfirmed = user.EmailConfirmed");
    }

    [Fact]
    public void Admin_user_editor_shows_email_confirmed_status()
    {
        var markup = Read("modules/identity/src/SufiChain.SufiPlatform.Identity.Blazor/Components/UserEditor.razor");
        var code = Read("modules/identity/src/SufiChain.SufiPlatform.Identity.Blazor/Components/UserEditor.razor.cs");
        markup.ShouldContain("EmailConfirmed");
        code.ShouldContain("_emailConfirmed = user.EmailConfirmed");
    }

    private static string Read(string relative)
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null && !Directory.Exists(Path.Combine(dir.FullName, "modules")))
        {
            dir = dir.Parent;
        }

        var root = dir?.FullName ?? throw new DirectoryNotFoundException("repo root");
        return File.ReadAllText(Path.Combine(root, relative.Replace('/', Path.DirectorySeparatorChar)));
    }
}
