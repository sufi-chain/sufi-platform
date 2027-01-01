using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging;
using SufiChain.SufiPlatform.Account.Localization;
using SufiChain.SufiPlatform.Account.Otp;
using SufiChain.SufiPlatform.Identity;
using SufiChain.SufiPlatform.Identity.Settings;
using SufiChain.SufiPlatform.Identity.Localization;
using Volo.Abp.Settings;

namespace SufiChain.SufiPlatform.Account.Blazor.Pages;

public partial class RegisterWithOtp
{
    [Inject]
    protected IAccountOtpAppService OtpAppService { get; set; } = default!;

    [Inject]
    protected IStringLocalizer<SufiIdentityResource> L { get; set; } = default!;

    [Inject]
    protected IStringLocalizer<SufiAccountResource> AccountL { get; set; } = default!;

    [Inject]
    protected ILogger<RegisterWithOtp> Logger { get; set; } = default!;

    [Inject]
    protected NavigationManager Navigation { get; set; } = default!;

    [Inject]
    protected ISettingProvider SettingProvider { get; set; } = default!;

    [SupplyParameterFromQuery]
    public string? ReturnUrl { get; set; }

    protected bool IsSelfRegistrationEnabled { get; private set; }

    protected bool IsRegistrationStateKnown { get; private set; }

    protected OtpOptionsDto? Options { get; set; }

    protected string Identifier { get; set; } = string.Empty;

    protected VerificationDeliveryChannel SelectedChannel { get; set; } = VerificationDeliveryChannel.Email;

    protected bool PhoneFirstSignIn => Options?.PhoneFirstSignIn == true;

    protected IReadOnlyList<VerificationDeliveryChannel> RegistrationChannels =>
        PhoneFirstSignIn
            ? (Options?.AvailableChannels.Where(channel => channel.IsPhoneChannel()).ToList()
               ?? [])
            : Options?.AvailableChannels ?? [];

    protected bool ShowChannelPicker =>
        RegistrationChannels.Count > 1;

    protected bool ShowEmailField =>
        SelectedChannel.IsPhoneChannel() && !PhoneFirstSignIn;

    protected bool ShowPhoneField =>
        !SelectedChannel.IsPhoneChannel();

    protected bool EmailRequired =>
        ShowEmailField;

    protected string RegisterInstructions =>
        PhoneFirstSignIn
            ? AccountL["RegisterWithOtpPhoneInstructions"]
            : AccountL["RegisterWithOtpInstructions"];

    protected string IdentifierLabel =>
        SelectedChannel.IsPhoneChannel() ? L["PhoneNumber"] : L["Email"];

    protected string IdentifierPlaceholder =>
        SelectedChannel.IsPhoneChannel() ? L["PhoneNumber"] : L["EnterEmail"];

    protected string IdentifierInputType =>
        SelectedChannel.IsPhoneChannel() ? "tel" : "email";

    protected string IdentifierAutoComplete =>
        SelectedChannel.IsPhoneChannel() ? "tel" : "email";

    protected string Code { get; set; } = string.Empty;

    protected string UserName { get; set; } = string.Empty;

    protected string EmailAddress { get; set; } = string.Empty;

    protected string PhoneNumber { get; set; } = string.Empty;

    protected string Password { get; set; } = string.Empty;

    protected string? RegistrationToken { get; set; }

    protected string? CaptchaChallengeId { get; set; }

    protected string? CaptchaAnswer { get; set; }

    protected string? CaptchaToken { get; set; }

    protected int CaptchaResetVersion { get; set; }

    protected int Step { get; set; } = 1;

    protected string? ErrorMessage { get; set; }

    protected string? SuccessMessage { get; set; }

    protected bool IsBusy { get; set; }

    protected DateTimeOffset? ResendAvailableAt { get; set; }

    protected bool ShowPasswordlessForm =>
        IsRegistrationStateKnown && RegisterOtpStartup.ShowsForm(
            new RegisterOtpStartup.Result(IsSelfRegistrationEnabled, Options, false));

    protected override async Task OnInitializedAsync()
    {
        var loaded = await RegisterOtpStartup.LoadAsync(
            async () => await IdentitySelfRegistrationRules.IsEnabledAsync(SettingProvider)
                && await SelfRegistrationPolicy.IsEnabledAsync(SettingProvider),
            () => OtpAppService.GetOtpOptionsAsync(),
            ex => Logger.LogWarning(ex, "Passwordless registration options could not be loaded."));
        IsSelfRegistrationEnabled = loaded.SelfRegistrationEnabled;
        Options = loaded.Options;
        IsRegistrationStateKnown = true;
        if (!loaded.SelfRegistrationEnabled)
        {
            ErrorMessage = L["Sufi.Identity:SelfRegistrationDisabled"];
            return;
        }

        if (!RegisterOtpStartup.ShowsForm(loaded))
        {
            ErrorMessage = AccountL["OtpRegistrationDisabled"];
            return;
        }

        SelectedChannel = Options!.DefaultChannel;
        if (PhoneFirstSignIn && !SelectedChannel.IsPhoneChannel())
        {
            var phoneChannel = RegistrationChannels.FirstOrDefault(channel => channel.IsPhoneChannel());
            if (phoneChannel.IsPhoneChannel())
            {
                SelectedChannel = phoneChannel;
            }
        }
    }

    protected virtual string GetChannelLabel(VerificationDeliveryChannel channel) => channel switch
    {
        VerificationDeliveryChannel.Sms => AccountL["ChannelSms"],
        VerificationDeliveryChannel.Voice => AccountL["ChannelVoice"],
        _ => AccountL["ChannelEmail"]
    };

    protected virtual string GetChannelIcon(VerificationDeliveryChannel channel) => channel switch
    {
        VerificationDeliveryChannel.Sms => "chat",
        VerificationDeliveryChannel.Voice => "phone",
        _ => "mail"
    };

    protected Task OnChannelChangedAsync(VerificationDeliveryChannel channel)
    {
        SelectedChannel = channel;
        return Task.CompletedTask;
    }

    protected virtual async Task OnSendCodeAsync()
    {
        if (!IsSelfRegistrationEnabled)
        {
            ErrorMessage = L["Sufi.Identity:SelfRegistrationDisabled"];
            return;
        }

        if (string.IsNullOrWhiteSpace(Identifier))
        {
            ErrorMessage = L["PleaseEnterAllFields"];
            return;
        }

        IsBusy = true;
        ErrorMessage = null;
        SuccessMessage = null;

        try
        {
            var result = await OtpAppService.SendRegistrationOtpAsync(new SendOtpInput
            {
                Identifier = Identifier,
                Channel = SelectedChannel,
                AppName = "Account",
                CaptchaChallengeId = CaptchaChallengeId,
                CaptchaAnswer = CaptchaAnswer,
                CaptchaToken = CaptchaToken
            });

            ResendAvailableAt = AccountUiErrors.ToResendAvailableAt(result);
            Step = 2;
            SuccessMessage = AccountL[OtpMessageKeys.CodeSent(SelectedChannel)];
        }
        catch (Exception ex)
        {
            ErrorMessage = AccountUiErrors.OtpSendFailure(
                Logger,
                AccountL,
                ex,
                "OtpSendFailed",
                out var resendAvailableAt);
            ResendAvailableAt = resendAvailableAt ?? ResendAvailableAt;
            CaptchaResetVersion++;
        }
        finally
        {
            IsBusy = false;
        }
    }

    /// <summary>
    /// Returns to the send step so a fresh captcha is solved before the next code is requested.
    /// </summary>
    protected virtual Task OnRequestNewCodeAsync()
    {
        Step = 1;
        Code = string.Empty;
        SuccessMessage = null;
        ErrorMessage = null;
        return Task.CompletedTask;
    }

    protected virtual async Task OnVerifyCodeAsync()
    {
        if (IsBusy)
        {
            return;
        }

        if (!IsSelfRegistrationEnabled)
        {
            ErrorMessage = L["Sufi.Identity:SelfRegistrationDisabled"];
            return;
        }

        if (string.IsNullOrWhiteSpace(Identifier) || string.IsNullOrWhiteSpace(Code))
        {
            ErrorMessage = L["PleaseEnterAllFields"];
            return;
        }

        IsBusy = true;
        ErrorMessage = null;

        try
        {
            var result = await OtpAppService.VerifyRegistrationOtpAsync(new VerifyOtpInput
            {
                Identifier = Identifier,
                Channel = SelectedChannel,
                Code = Code
            });

            RegistrationToken = result.RegistrationToken;
            Step = 3;
            SuccessMessage = AccountL["OtpVerifiedContinueRegistration"];
        }
        catch (Exception ex)
        {
            ErrorMessage = AccountUiErrors.LocalizedFailure(
                Logger,
                AccountL,
                ex,
                "OtpVerifyFailed");
        }
        finally
        {
            IsBusy = false;
        }
    }

    protected virtual async Task OnRegisterAsync()
    {
        if (!await IdentitySelfRegistrationRules.IsEnabledAsync(SettingProvider)
            || !await SelfRegistrationPolicy.IsEnabledAsync(SettingProvider))
        {
            IsSelfRegistrationEnabled = false;
            ErrorMessage = L["Sufi.Identity:SelfRegistrationDisabled"];
            return;
        }

        if (string.IsNullOrWhiteSpace(RegistrationToken) ||
            string.IsNullOrWhiteSpace(UserName) ||
            string.IsNullOrWhiteSpace(Password) ||
            (EmailRequired && string.IsNullOrWhiteSpace(EmailAddress)) ||
            (!SelectedChannel.IsPhoneChannel() && string.IsNullOrWhiteSpace(PhoneNumber)))
        {
            ErrorMessage = L["PleaseEnterAllFields"];
            return;
        }

        if (PhoneFirstSignIn &&
            string.IsNullOrWhiteSpace(EmailAddress) &&
            !RegistrationEmailResolver.IsValidMailboxLocalPart(UserName))
        {
            ErrorMessage = AccountL["InvalidMailboxUserName"];
            return;
        }

        IsBusy = true;
        ErrorMessage = null;

        try
        {
            var registered = await OtpAppService.RegisterWithOtpAsync(new RegisterWithOtpDto
            {
                RegistrationToken = RegistrationToken,
                UserName = UserName,
                EmailAddress = SelectedChannel.IsPhoneChannel()
                    ? (string.IsNullOrWhiteSpace(EmailAddress) ? null : EmailAddress)
                    : Identifier,
                PhoneNumber = SelectedChannel.IsPhoneChannel() ? Identifier : PhoneNumber,
                Password = Password,
                AppName = "Account",
                ReturnUrl = ReturnUrl
            });

            if (!SelectedChannel.IsPhoneChannel() &&
                await IdentityPhoneConfirmationRules.IsRequiredForRegistrationAsync(SettingProvider))
            {
                if (string.IsNullOrWhiteSpace(registered.PhoneConfirmationToken))
                {
                    ErrorMessage = AccountL["ConfirmPhoneSessionInvalid"];
                    return;
                }

                Navigation.NavigateTo(
                    "/account/confirm-phone?token=" + Uri.EscapeDataString(registered.PhoneConfirmationToken),
                    forceLoad: true);
                return;
            }

            if (!string.IsNullOrWhiteSpace(registered.LoginCompletionToken))
            {
                var returnUrlEnc = Uri.EscapeDataString(ReturnUrl ?? "/");
                Navigation.NavigateTo(
                    $"/account/complete-login?token={Uri.EscapeDataString(registered.LoginCompletionToken)}&returnUrl={returnUrlEnc}",
                    forceLoad: true);
                return;
            }

            Navigation.NavigateTo("/account/login?registered=true", forceLoad: true);
        }
        catch (Exception ex)
        {
            ErrorMessage = AccountUiErrors.LocalizedFailure(
                Logger,
                AccountL,
                ex,
                "RegistrationFailed");
        }
        finally
        {
            IsBusy = false;
        }
    }

}
