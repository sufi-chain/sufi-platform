using System.Reflection;
using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Shouldly;
using SufiChain.SufiPlatform.Account.Controllers;
using Xunit;

namespace SufiChain.SufiPlatform.Account;

public class AccountModuleReviewTests
{
    [Fact]
    public void Account_solution_lists_current_platform_projects()
    {
        var slnx = File.ReadAllText(AccountPath("SufiChain.SufiPlatform.Account.slnx"));
        slnx.ShouldContain("SufiChain.SufiPlatform.Account.Application.Contracts");
        slnx.ShouldContain("SufiChain.SufiPlatform.Account.Application");
        slnx.ShouldContain("SufiChain.SufiPlatform.Account.Blazor");
        slnx.ShouldContain("SufiChain.SufiPlatform.Account.Domain.Shared");
        slnx.ShouldContain("SufiChain.SufiPlatform.Account.HttpApi");
        slnx.ShouldContain("SufiChain.SufiPlatform.Account.HttpApi.Client");
        slnx.ShouldNotContain("SufiChain.SufiAbp.Account");
        File.Exists(AccountPath("src", "SufiChain.SufiPlatform.Account.Application", "SufiChain.SufiPlatform.Account.Application.csproj"))
            .ShouldBeTrue();
    }

    [Theory]
    [InlineData("en")]
    [InlineData("fa")]
    [InlineData("ar")]
    [InlineData("es")]
    public void Account_localization_has_unique_keys_and_password_reuse_text(string culture)
    {
        var path = AccountPath(
            "src",
            "SufiChain.SufiPlatform.Account.Domain.Shared",
            "Localization",
            "Account",
            culture + ".json");
        var raw = File.ReadAllText(path);
        using var document = JsonDocument.Parse(raw);
        var texts = document.RootElement.GetProperty("texts");
        texts.TryGetProperty("NewPasswordSameAsOld", out var sameAsOld).ShouldBeTrue();
        sameAsOld.GetString().ShouldNotBeNullOrWhiteSpace();
        texts.TryGetProperty("ConfirmPhoneProcessing", out var processing).ShouldBeTrue();
        processing.GetString().ShouldNotBeNullOrWhiteSpace();
        texts.TryGetProperty("PhoneNumber:TooLong", out var tooLong).ShouldBeTrue();
        tooLong.GetString().ShouldNotBeNullOrWhiteSpace();
        texts.TryGetProperty("UnlinkAccountConfirm", out var unlink).ShouldBeTrue();
        unlink.GetString().ShouldNotBeNullOrWhiteSpace();

        var keys = texts.EnumerateObject().Select(property => property.Name).ToList();
        keys.Count.ShouldBe(keys.Distinct(StringComparer.Ordinal).Count());
        raw.Split("\"UnlinkAccountConfirm\"", StringSplitOptions.None).Length.ShouldBe(2);
    }

    [Fact]
    public void Account_blazor_pages_use_the_account_app_name_and_local_redirects()
    {
        var blazor = AccountPath("src", "SufiChain.SufiPlatform.Account.Blazor");
        foreach (var file in Directory.GetFiles(blazor, "*.*", SearchOption.AllDirectories)
                     .Where(path => path.EndsWith(".cs", StringComparison.OrdinalIgnoreCase)
                         || path.EndsWith(".razor", StringComparison.OrdinalIgnoreCase)))
        {
            var source = File.ReadAllText(file);
            source.ShouldNotContain("AppName = \"DemoApp\"");
        }

        File.ReadAllText(Path.Combine(blazor, "Pages", "Login.razor"))
            .ShouldContain("PostLoginReturnUrl.Resolve(ReturnUrl)");
        File.ReadAllText(Path.Combine(blazor, "Pages", "Register.razor.cs"))
            .ShouldContain("PostLoginReturnUrl.Resolve(ReturnUrl)");
        File.ReadAllText(Path.Combine(blazor, "Pages", "LoginWith2fa.razor.cs"))
            .ShouldContain("PostLoginReturnUrl.Resolve(ReturnUrl)");
        File.ReadAllText(Path.Combine(blazor, "Components", "Profile", "TwoFactorSettings.razor.cs"))
            .ShouldContain("PostLoginReturnUrl.Resolve(ReturnUrl)");
    }

    [Fact]
    public void Account_fody_weavers_disable_captured_synchronization_context()
    {
        foreach (var weaver in Directory.GetFiles(AccountPath(), "FodyWeavers.xml", SearchOption.AllDirectories)
                     .Concat(Directory.GetFiles(
                         TestPath(),
                         "FodyWeavers.xml",
                         SearchOption.AllDirectories)))
        {
            File.ReadAllText(weaver).ShouldContain("ContinueOnCapturedContext=\"false\"");
        }
    }

    [Fact]
    public void Anonymous_account_http_endpoints_are_marked_allow_anonymous()
    {
        typeof(AccountController).GetMethod(nameof(AccountController.SendPasswordResetCodeAsync))!
            .GetCustomAttribute<AllowAnonymousAttribute>().ShouldNotBeNull();
        typeof(AccountController).GetMethod(nameof(AccountController.ResetPasswordAsync))!
            .GetCustomAttribute<AllowAnonymousAttribute>().ShouldNotBeNull();
        typeof(AccountOtpController).GetCustomAttribute<AllowAnonymousAttribute>().ShouldNotBeNull();
        typeof(AccountTwoFactorController).GetMethod(nameof(AccountTwoFactorController.GetLoginOptionsAsync))!
            .GetCustomAttribute<AllowAnonymousAttribute>().ShouldNotBeNull();
        typeof(AccountTwoFactorController).GetMethod(nameof(AccountTwoFactorController.CompleteTwoFactorLoginAsync))!
            .GetCustomAttribute<AllowAnonymousAttribute>().ShouldNotBeNull();
        typeof(IdentityLinkUserController).GetMethod(nameof(IdentityLinkUserController.VerifyLinkTokenAsync))!
            .GetCustomAttribute<AllowAnonymousAttribute>().ShouldNotBeNull();
        typeof(AccountTwoFactorAppService).GetMethod(nameof(AccountTwoFactorAppService.GetPostLoginRedirectUrlAsync))!
            .ShouldNotBeNull();
        File.ReadAllText(AccountPath(
                "src",
                "SufiChain.SufiPlatform.Account.Application",
                "AccountTwoFactorAppService.cs"))
            .ShouldContain("CurrentUser.Id != userId");
        File.ReadAllText(AccountPath(
                "src",
                "SufiChain.SufiPlatform.Account.HttpApi",
                "SufiAccountHttpApiModule.cs"))
            .ShouldContain("AddAssemblyResource");
        new OptionalPhoneAttribute().FormatErrorMessage("PhoneNumber").ShouldBe("PhoneNumber:Invalid");
    }

    [Fact]
    public void Http_api_project_references_contracts_once()
    {
        var csproj = File.ReadAllText(AccountPath(
            "src",
            "SufiChain.SufiPlatform.Account.HttpApi",
            "SufiChain.SufiPlatform.Account.HttpApi.csproj"));
        csproj.Split("SufiChain.SufiPlatform.Account.Application.Contracts.csproj", StringSplitOptions.None)
            .Length.ShouldBe(2);
    }

    private static string AccountPath(params string[] parts)
    {
        return Path.Combine(new[] { RepoRoot(), "modules", "account" }.Concat(parts).ToArray());
    }

    private static string TestPath()
    {
        return Path.Combine(RepoRoot(), "test", "account", "SufiChain.SufiPlatform.Account.Application.Tests");
    }

    private static string RepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null && !Directory.Exists(Path.Combine(dir.FullName, "modules", "account")))
        {
            dir = dir.Parent;
        }

        dir.ShouldNotBeNull();
        return dir.FullName;
    }
}
