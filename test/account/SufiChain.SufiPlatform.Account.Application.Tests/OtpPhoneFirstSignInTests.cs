using NSubstitute;
using Shouldly;
using SufiChain.SufiPlatform.Identity;
using SufiChain.SufiPlatform.Identity.Settings;
using Volo.Abp.Settings;
using Xunit;

namespace SufiChain.SufiPlatform.Account;

public class OtpPhoneFirstSignInTests
{
    [Fact]
    public async Task Options_enable_phone_first_sign_in_only_when_a_phone_channel_is_available()
    {
        var settings = EnabledOtpSettings(phoneFirst: true);
        var channels = Substitute.For<IVerificationChannelAvailabilityChecker>();
        channels.GetAvailableChannelsAsync()
            .Returns(new[] { VerificationDeliveryChannel.Sms });
        var resolver = Substitute.For<IVerificationChannelResolver>();
        resolver.ResolveAsync(Arg.Any<VerificationPurpose>(), Arg.Any<VerificationDeliveryChannel?>())
            .Returns(VerificationDeliveryChannel.Sms);

        var service = CreateService(settings, resolver, channels);
        var options = await service.GetOtpOptionsAsync();

        options.AllowRegistration.ShouldBeTrue();
        options.PhoneFirstSignIn.ShouldBeTrue();
        IdentitySettingNames.Otp.PhoneFirstSignIn.ShouldBe("Sufi.Identity.Otp.PhoneFirstSignIn");
    }

    [Fact]
    public async Task Options_keep_phone_first_sign_in_off_when_only_email_is_available()
    {
        var settings = EnabledOtpSettings(phoneFirst: true);
        var channels = Substitute.For<IVerificationChannelAvailabilityChecker>();
        channels.GetAvailableChannelsAsync()
            .Returns(new[] { VerificationDeliveryChannel.Email });
        var resolver = Substitute.For<IVerificationChannelResolver>();
        resolver.ResolveAsync(Arg.Any<VerificationPurpose>(), Arg.Any<VerificationDeliveryChannel?>())
            .Returns(VerificationDeliveryChannel.Email);

        var service = CreateService(settings, resolver, channels);
        var options = await service.GetOtpOptionsAsync();

        options.PhoneFirstSignIn.ShouldBeFalse();
    }

    [Fact]
    public async Task Password_registration_is_rejected_when_phone_first_sign_in_is_on()
    {
        var settings = EnabledOtpSettings(phoneFirst: true);
        settings.GetOrNullAsync(IdentitySettingNames.Registration.EnableSelfRegistration).Returns("true");
        var channels = Substitute.For<IVerificationChannelAvailabilityChecker>();
        channels.GetAvailableChannelsAsync()
            .Returns(new[] { VerificationDeliveryChannel.Sms });

        var service = new AccountAppService(
            null!,
            null!,
            null!,
            null!,
            null!,
            null!,
            null!,
            settings,
            null!,
            null!,
            channels);

        var exception = await Should.ThrowAsync<Volo.Abp.BusinessException>(() => service.RegisterAsync(new RegisterDto
        {
            UserName = "new-user",
            EmailAddress = "new-user@example.com",
            Password = "unused-password",
            PhoneNumber = "+989121234567",
            AppName = "tests"
        }));

        exception.Code.ShouldBe(AccountErrorCodes.PhoneFirstRegistrationRequired);
    }

    [Fact]
    public void Register_pages_sign_in_after_otp_and_keep_the_otp_captcha()
    {
        var platform = PlatformRoot();
        var registerOtp = File.ReadAllText(Path.Combine(
            platform.FullName,
            "modules/account/src/SufiChain.SufiPlatform.Account.Blazor/Pages/RegisterWithOtp.razor.cs"));
        registerOtp.ShouldContain("registered.LoginCompletionToken");
        registerOtp.ShouldContain("/account/complete-login?token=");
        registerOtp.ShouldContain("PhoneFirstSignIn");
        registerOtp.ShouldContain("ShowPhoneField");
        registerOtp.ShouldContain("AccountL[\"InvalidMailboxUserName\"]");
        registerOtp.ShouldNotContain("= L[\"InvalidMailboxUserName\"]");

        var registerOtpMarkup = File.ReadAllText(Path.Combine(
            platform.FullName,
            "modules/account/src/SufiChain.SufiPlatform.Account.Blazor/Pages/RegisterWithOtp.razor"));
        registerOtpMarkup.ShouldContain("Purpose=\"CaptchaPurpose.OtpSend\"");
        registerOtpMarkup.ShouldContain("ShowEmailField");
        registerOtpMarkup.ShouldContain("ShowPhoneField");
        registerOtpMarkup.ShouldContain("OtpCodeInput");
        registerOtpMarkup.ShouldContain("RegisterInstructions");
        registerOtpMarkup.ShouldNotContain("password=true");
        registerOtpMarkup.ShouldContain("PhoneFirstSignIn");

        var registerCode = File.ReadAllText(Path.Combine(
            platform.FullName,
            "modules/account/src/SufiChain.SufiPlatform.Account.Blazor/Pages/Register.razor.cs"));
        registerCode.ShouldContain("otpOptions.PhoneFirstSignIn");
        registerCode.ShouldNotContain("PasswordRegister");
        registerCode.ShouldContain("IsRegistrationStateKnown = true");
        registerCode.ShouldContain("AccountL[\"InvalidMailboxUserName\"]");
        registerCode.ShouldNotContain("= L[\"InvalidMailboxUserName\"]");

        var loginOtpMarkup = File.ReadAllText(Path.Combine(
            platform.FullName,
            "modules/account/src/SufiChain.SufiPlatform.Account.Blazor/Pages/LoginWithOtp.razor"));
        loginOtpMarkup.ShouldContain("Purpose=\"CaptchaPurpose.OtpSend\"");
        loginOtpMarkup.ShouldContain("OtpCodeInput");

        var captcha = File.ReadAllText(Path.Combine(
            platform.FullName,
            "modules/account/src/SufiChain.SufiPlatform.Account.Blazor/Components/SufiCaptcha.razor.cs"));
        captcha.ShouldContain("CaptchaProviderNames.Recaptcha");
        captcha.ShouldContain("CaptchaPurpose.OtpSend");

        var otpCss = File.ReadAllText(Path.Combine(
            platform.FullName,
            "modules/account/src/SufiChain.SufiPlatform.Account.Blazor/wwwroot/css/otp-code-input.css"));
        otpCss.ShouldContain("--account-border-strong");
        otpCss.ShouldContain("--sb-color-control-border");
        otpCss.ShouldContain("input.account-otp-box");
        otpCss.ShouldContain("border-style: solid");
        otpCss.ShouldNotContain("var(--sb-border-color");

        var confirmPhone = File.ReadAllText(Path.Combine(
            platform.FullName,
            "modules/account/src/SufiChain.SufiPlatform.Account.Blazor/Pages/ConfirmPhone.razor"));
        confirmPhone.ShouldContain("!ConfirmedUserId.HasValue");

        var login = File.ReadAllText(Path.Combine(
            platform.FullName,
            "modules/account/src/SufiChain.SufiPlatform.Account.Blazor/Pages/Login.razor"));
        login.ShouldContain("IsRequiredToConfirmPhoneToSignInAsync");
        login.ShouldContain("/account/confirm-phone?token=");
    }

    private static AccountOtpAppService CreateService(
        ISettingProvider settings,
        IVerificationChannelResolver resolver,
        IVerificationChannelAvailabilityChecker channels)
    {
        return new AccountOtpAppService(
            null!,
            null!,
            null!,
            settings,
            null!,
            resolver,
            channels,
            null!,
            null!,
            null!,
            null!,
            null!);
    }

    private static ISettingProvider EnabledOtpSettings(bool phoneFirst)
    {
        var settings = Substitute.For<ISettingProvider>();
        settings.GetOrNullAsync(Arg.Any<string>()).Returns((string?)null);
        settings.GetOrNullAsync(IdentitySettingNames.Otp.IsEnabled).Returns("true");
        settings.GetOrNullAsync(IdentitySettingNames.Otp.AllowRegistration).Returns("true");
        settings.GetOrNullAsync(IdentitySettingNames.Otp.PhoneFirstSignIn).Returns(phoneFirst ? "true" : "false");
        settings.GetOrNullAsync(IdentitySettingNames.Otp.AllowedChannels).Returns("Email,Sms,Voice");
        settings.GetOrNullAsync(IdentitySettingNames.Registration.EnableSelfRegistration).Returns("true");
        return settings;
    }

    private static DirectoryInfo PlatformRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null && !Directory.Exists(Path.Combine(dir.FullName, "modules", "identity")))
        {
            dir = dir.Parent;
        }

        dir.ShouldNotBeNull();
        return dir;
    }
}
