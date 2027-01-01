using Microsoft.AspNetCore.Authentication;
using SufiChain.SufiPlatform.Account;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging;
using System.Reflection;
using IdentityUser = SufiChain.SufiPlatform.Identity.IdentityUser;
using SufiChain.SufiPlatform;
using SufiChain.SufiPlatform.Account.Localization;
using SufiChain.SufiPlatform.Identity;
using SufiChain.SufiPlatform.Identity.Localization;
using SufiChain.SufiPlatform.Identity.Settings;
using SufiChain.SufiPlatform.UI.Abstractions.Account;
using Volo.Abp.Settings;

namespace SufiChain.SufiPlatform.Account.Blazor.Pages;

public partial class Register
{
    [Inject]
    protected IAccountAppService AccountAppService { get; set; } = default!;

    [Inject]
    protected IAccountOtpAppService OtpAppService { get; set; } = default!;

    [Inject]
    protected SignInManager<IdentityUser> SignInManager { get; set; } = default!;

    [Inject]
    protected IdentityUserManager UserManager { get; set; } = default!;

    [Inject]
    protected IAuthenticationSchemeProvider SchemeProvider { get; set; } = default!;

    [Inject]
    protected IStringLocalizer<SufiIdentityResource> L { get; set; } = default!;

    [Inject]
    protected IStringLocalizer<SufiAccountResource> AccountL { get; set; } = default!;

    [Inject]
    protected ILogger<Register> Logger { get; set; } = default!;

    [Inject]
    protected NavigationManager Navigation { get; set; } = default!;

    [Inject]
    protected ILoginCompletionTokenStore TokenStore { get; set; } = default!;

    [Inject]
    protected ISettingProvider SettingProvider { get; set; } = default!;

    [Inject]
    protected IExternalAuthLoginProviderFilter ExternalAuthLoginProviderFilter { get; set; } = default!;

    [CascadingParameter]
    public HttpContext? HttpContext { get; set; }

    [SupplyParameterFromQuery]
    public string? ReturnUrl { get; set; }

    [SupplyParameterFromQuery(Name = "isExternalLogin")]
    public bool IsExternalLogin { get; set; }

    [SupplyParameterFromQuery(Name = "externalLoginAuthSchema")]
    public string? ExternalLoginAuthSchema { get; set; }

    [SupplyParameterFromQuery(Name = "email")]
    public string? EmailFromQuery { get; set; }

    [SupplyParameterFromQuery(Name = "error")]
    public string? ErrorFromQuery { get; set; }

    [SupplyParameterFromForm]
    public RegisterInputModel Input { get; set; } = new();

    public string? ConfirmPassword { get; set; }

    protected string? ErrorMessage { get; set; }

    protected Dictionary<string, string> FieldErrors { get; } = new(StringComparer.Ordinal);

    protected int PasswordMinLength { get; private set; } = 6;

    protected bool IsSubmitting { get; set; }

    protected IList<AuthenticationScheme> ExternalSchemes { get; set; } = Array.Empty<AuthenticationScheme>();

    protected IReadOnlyList<string> ExternalSchemeNames =>
        ExternalSchemes.Select(scheme => scheme.Name).ToList();

    protected bool IsSelfRegistrationEnabled { get; private set; }

    protected bool IsRegistrationStateKnown { get; private set; }

    protected bool IsOtpRegistrationEnabled { get; private set; }

    protected bool RequiresPhoneConfirmation { get; private set; }

    protected string? CaptchaChallengeId { get; set; }

    protected string? CaptchaAnswer { get; set; }

    protected string? CaptchaToken { get; set; }

    protected int CaptchaResetVersion { get; set; }

    protected override async Task OnInitializedAsync()
    {
        if (IsExternalLogin && !string.IsNullOrEmpty(EmailFromQuery))
        {
            Input ??= new RegisterInputModel();
            Input.EmailAddress = EmailFromQuery;
        }

        if (!string.IsNullOrEmpty(ErrorFromQuery))
        {
            ErrorMessage = ErrorFromQuery;
        }

        var allSchemes = await SchemeProvider.GetAllSchemesAsync();
        var namedSchemes = allSchemes.Where(scheme => !string.IsNullOrEmpty(scheme.DisplayName)).ToList();
        var enabledNames = await ExternalAuthLoginProviderFilter.FilterEnabledAsync(namedSchemes.Select(scheme => scheme.Name));
        var enabled = new HashSet<string>(enabledNames, StringComparer.OrdinalIgnoreCase);
        ExternalSchemes = namedSchemes.Where(scheme => enabled.Contains(scheme.Name)).ToList();
        IsSelfRegistrationEnabled = await IdentitySelfRegistrationRules.IsEnabledAsync(SettingProvider)
            && await SelfRegistrationPolicy.IsEnabledAsync(SettingProvider);
        IsOtpRegistrationEnabled = IsSelfRegistrationEnabled
            && await SettingProvider.IsTrueAsync(IdentitySettingNames.Otp.IsEnabled)
            && await SettingProvider.IsTrueAsync(IdentitySettingNames.Otp.AllowRegistration);
        RequiresPhoneConfirmation = await IdentityPhoneConfirmationRules.IsRequiredForRegistrationAsync(SettingProvider);
        PasswordMinLength = await SettingProvider.GetAsync(IdentitySettingNames.Password.RequiredLength, 6);

        if (!IsExternalLogin && IsOtpRegistrationEnabled)
        {
            try
            {
                var otpOptions = await OtpAppService.GetOtpOptionsAsync();
                if (otpOptions.PhoneFirstSignIn)
                {
                    var otpRegisterUrl = "/account/register-otp";
                    if (!string.IsNullOrWhiteSpace(ReturnUrl))
                    {
                        otpRegisterUrl += "?returnUrl=" + Uri.EscapeDataString(ReturnUrl);
                    }

                    Navigation.NavigateTo(otpRegisterUrl, forceLoad: true);
                    return;
                }
            }
            catch (Exception ex)
            {
                Logger.LogWarning(ex, "OTP first sign-in options could not be loaded.");
            }
        }

        IsRegistrationStateKnown = true;
    }

    protected virtual async Task OnRegisterAsync()
    {
        if (IsSubmitting)
        {
            return;
        }

        if (!await IdentitySelfRegistrationRules.IsEnabledAsync(SettingProvider)
            || !await SelfRegistrationPolicy.IsEnabledAsync(SettingProvider))
        {
            IsSelfRegistrationEnabled = false;
            ErrorMessage = L["Sufi.Identity:SelfRegistrationDisabled"];
            return;
        }

        try
        {
            var otpOptions = await OtpAppService.GetOtpOptionsAsync();
            if (otpOptions.PhoneFirstSignIn)
            {
                Navigation.NavigateTo("/account/register-otp", forceLoad: true);
                return;
            }
        }
        catch (Exception ex)
        {
            Logger.LogWarning(ex, "OTP first sign-in options could not be loaded.");
        }

        Input ??= new RegisterInputModel();
        FieldErrors.Clear();

        if (string.IsNullOrWhiteSpace(Input.UserName) ||
            string.IsNullOrWhiteSpace(Input.Password) ||
            string.IsNullOrWhiteSpace(ConfirmPassword) ||
            string.IsNullOrWhiteSpace(Input.PhoneNumber))
        {
            ErrorMessage = L["PleaseEnterAllFields"];
            return;
        }

        if (string.IsNullOrWhiteSpace(Input.EmailAddress) &&
            !RegistrationEmailResolver.IsValidMailboxLocalPart(Input.UserName))
        {
            FieldErrors[AccountIdentityErrorMap.EmailField] = AccountL["InvalidMailboxUserName"];
            ErrorMessage = AccountL["InvalidMailboxUserName"];
            return;
        }

        var formError = RegisterFormCheck.Error(Input.EmailAddress, Input.Password, ConfirmPassword);
        if (formError != null)
        {
            var field = formError == "InvalidEmail"
                ? AccountIdentityErrorMap.EmailField
                : AccountIdentityErrorMap.PasswordField;
            FieldErrors[field] = L[formError];
            ErrorMessage = L[formError];
            return;
        }

        var lengthError = RegisterFormCheck.PasswordLengthError(Input.Password, PasswordMinLength);
        if (lengthError != null)
        {
            FieldErrors[AccountIdentityErrorMap.PasswordField] = L[lengthError];
            ErrorMessage = L[lengthError];
            return;
        }

        IsSubmitting = true;
        var navigationStarted = false;

        try
        {
            var registered = await AccountAppService.RegisterAsync(new RegisterDto
            {
                UserName = Input.UserName,
                EmailAddress = string.IsNullOrWhiteSpace(Input.EmailAddress) ? null : Input.EmailAddress,
                Password = Input.Password,
                PhoneNumber = Input.PhoneNumber,
                AppName = "Account",
                ReturnUrl = ReturnUrl,
                CaptchaChallengeId = CaptchaChallengeId,
                CaptchaAnswer = CaptchaAnswer,
                CaptchaToken = CaptchaToken
            });

            if (RequiresPhoneConfirmation)
            {
                if (string.IsNullOrWhiteSpace(registered.PhoneConfirmationToken))
                {
                    ErrorMessage = AccountL["ConfirmPhoneSessionInvalid"];
                    return;
                }

                navigationStarted = true;
                Navigation.NavigateTo(
                    "/account/confirm-phone?token=" + Uri.EscapeDataString(registered.PhoneConfirmationToken) + "&sent=true",
                    forceLoad: true);
                return;
            }

            if (!registered.EmailConfirmed && await RequiresEmailConfirmationBeforeSignInAsync())
            {
                navigationStarted = true;
                var confirmationEmail = string.IsNullOrWhiteSpace(registered.Email)
                    ? Input.EmailAddress
                    : registered.Email;
                Navigation.NavigateTo(
                    $"/account/email-confirmation-sent?email={Uri.EscapeDataString(confirmationEmail ?? string.Empty)}",
                    forceLoad: true);
                return;
            }

            var user = await UserManager.FindByNameAsync(Input.UserName);
            if (user != null)
            {
                if (TokenStore.IsSupported)
                {
                    var token = await TokenStore.CreateAsync(user.Id, ReturnUrl, rememberMe: false);
                    var returnUrlEnc = Uri.EscapeDataString(ReturnUrl ?? "/");
                    navigationStarted = true;
                    Navigation.NavigateTo(
                        $"/account/complete-login?token={Uri.EscapeDataString(token)}&returnUrl={returnUrlEnc}",
                        forceLoad: true);
                    return;
                }

                if (HttpContext != null)
                {
                    await SignInManager.SignInAsync(user, isPersistent: false);
                    navigationStarted = true;
                    HttpContext.Response.Redirect(PostLoginReturnUrl.Resolve(ReturnUrl));
                    return;
                }
            }

            navigationStarted = true;
            Navigation.NavigateTo("/account/login?registered=true", forceLoad: true);
        }
        catch (Exception ex)
        {
            Logger.LogError(ex, "Account UI operation failed ({Key}).", "RegistrationFailed");
            ApplyIdentityFieldErrors(ex);
            ErrorMessage = GetRegistrationErrorMessage(ex);
        }
        finally
        {
            if (!navigationStarted)
            {
                IsSubmitting = false;
                CaptchaResetVersion++;
            }
        }
    }

    private void ApplyIdentityFieldErrors(Exception exception)
    {
        if (exception is not AbpIdentityResultException identityException)
        {
            return;
        }

        var messages = AccountIdentityErrorMap.FieldMessages(
            identityException.IdentityResult.Errors,
            error =>
            {
                var localized = L[$"IdentityError:{error.Code}"];
                return localized.ResourceNotFound ? error.Description : localized.Value;
            });

        foreach (var pair in messages)
        {
            FieldErrors[pair.Key] = pair.Value;
        }
    }

    protected virtual string GetRegistrationErrorMessage(Exception exception)
    {
        if (exception.InnerException != null &&
            IsGenericExceptionMessage(exception.Message))
        {
            var innerMessage = GetRegistrationErrorMessage(exception.InnerException);
            if (!string.Equals(innerMessage, AccountL["RegistrationFailed"].Value, StringComparison.Ordinal))
            {
                return innerMessage;
            }
        }

        if (exception is AbpIdentityResultException identityException)
        {
            return LocalizeIdentityErrors(identityException.IdentityResult.Errors);
        }

        var code = GetPropertyValue<string>(exception, "Code");
        var remoteError = GetPropertyValue<object>(exception, "Error");
        code ??= GetPropertyValue<string>(remoteError, "Code");
        code ??= exception.Data["Code"]?.ToString();

        if (!string.IsNullOrWhiteSpace(code))
        {
            var localized = L[code];
            if (!localized.ResourceNotFound)
            {
                return localized.Value;
            }
        }

        var remoteMessage = GetPropertyValue<string>(remoteError, "Message");
        if (!string.IsNullOrWhiteSpace(remoteMessage) && !IsGenericExceptionMessage(remoteMessage))
        {
            return remoteMessage;
        }

        var dataMessage = exception.Data["Message"]?.ToString();
        if (!string.IsNullOrWhiteSpace(dataMessage) && !IsGenericExceptionMessage(dataMessage))
        {
            return dataMessage;
        }

        return AccountL["RegistrationFailed"];
    }

    private string LocalizeIdentityErrors(IEnumerable<IdentityError> errors)
    {
        var messages = errors
            .Select(error =>
            {
                var localized = L[$"IdentityError:{error.Code}"];
                return localized.ResourceNotFound ? error.Description : localized.Value;
            })
            .Where(message => !string.IsNullOrWhiteSpace(message))
            .Distinct(StringComparer.Ordinal)
            .ToArray();

        return messages.Length > 0
            ? string.Join(" ", messages)
            : AccountL["RegistrationFailed"];
    }

    private static T? GetPropertyValue<T>(object? instance, string propertyName)
    {
        if (instance == null)
        {
            return default;
        }

        var property = instance.GetType().GetProperty(
            propertyName,
            BindingFlags.Instance | BindingFlags.Public);

        return property?.GetValue(instance) is T value ? value : default;
    }

    private static bool IsGenericExceptionMessage(string? message)
    {
        return string.IsNullOrWhiteSpace(message) ||
               (message.StartsWith("Exception of type '", StringComparison.Ordinal) &&
                message.EndsWith("' was thrown.", StringComparison.Ordinal));
    }

    protected virtual async Task<bool> RequiresEmailConfirmationBeforeSignInAsync()
    {
        return await IdentityEmailConfirmationRules.IsSignInBlockedUntilEmailConfirmedAsync(SettingProvider);
    }

    public class RegisterInputModel
    {
        public string UserName { get; set; } = string.Empty;

        public string EmailAddress { get; set; } = string.Empty;

        public string Password { get; set; } = string.Empty;

        public string PhoneNumber { get; set; } = string.Empty;
    }
}
