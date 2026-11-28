using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging;
using SufiChain.SufiPlatform.Account.Localization;
using SufiChain.SufiPlatform.Identity.Localization;

namespace SufiChain.SufiPlatform.Account.Blazor.Pages;

public partial class ForgotPassword
{
    [Inject]
    protected IAccountAppService AccountAppService { get; set; } = default!;

    [Inject]
    protected IStringLocalizer<SufiIdentityResource> L { get; set; } = default!;

    [Inject]
    protected IStringLocalizer<SufiAccountResource> AccountL { get; set; } = default!;

    [Inject]
    protected ILogger<ForgotPassword> Logger { get; set; } = default!;

    [SupplyParameterFromQuery]
    public string? ReturnUrl { get; set; }

    private ForgotPasswordInputModel _input = new();

    [SupplyParameterFromForm]
    public ForgotPasswordInputModel Input
    {
        get => _input;
        set => _input = value;
    }

    protected string? CaptchaChallengeId { get; set; }

    protected string? CaptchaAnswer { get; set; }

    protected string? CaptchaToken { get; set; }

    protected string? SuccessMessage { get; set; }

    protected string? ErrorMessage { get; set; }

    protected string? CaptchaError { get; set; }

    protected int CaptchaResetVersion { get; set; }

    protected bool IsSubmitting { get; set; }

    protected virtual async Task OnSubmitAsync()
    {
        if (string.IsNullOrWhiteSpace(Input.Email))
        {
            ErrorMessage = L["PleaseEnterAllFields"];
            CaptchaError = null;
            return;
        }

        IsSubmitting = true;
        SuccessMessage = null;
        ErrorMessage = null;
        CaptchaError = null;

        try
        {
            await AccountAppService.SendPasswordResetCodeAsync(new SendPasswordResetCodeDto
            {
                Email = Input.Email,
                AppName = "DemoApp",
                ReturnUrl = ReturnUrl,
                CaptchaChallengeId = CaptchaChallengeId,
                CaptchaAnswer = CaptchaAnswer,
                CaptchaToken = CaptchaToken
            });

            SuccessMessage = AccountL["PasswordResetEmailSent"];
        }
        catch (Exception ex) when (ForgotPasswordFeedback.IsCaptchaFailure(ex))
        {
            CaptchaError = L[ForgotPasswordFeedback.CaptchaErrorKey];
            CaptchaResetVersion++;
        }
        catch (Exception ex)
        {
            ErrorMessage = AccountUiErrors.LocalizedFailure(
                Logger,
                AccountL,
                ex,
                "PasswordResetRequestFailed");
        }
        finally
        {
            IsSubmitting = false;
        }
    }

    public class ForgotPasswordInputModel
    {
        public string Email { get; set; } = string.Empty;
    }
}
