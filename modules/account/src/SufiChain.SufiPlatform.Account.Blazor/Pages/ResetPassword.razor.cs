using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging;
using Microsoft.JSInterop;
using SufiChain.SufiPlatform.Account.Localization;
using SufiChain.SufiPlatform.Identity.Localization;

namespace SufiChain.SufiPlatform.Account.Blazor.Pages;

public partial class ResetPassword
{
    [Inject]
    protected IAccountAppService AccountAppService { get; set; } = default!;

    [Inject]
    protected IStringLocalizer<SufiIdentityResource> L { get; set; } = default!;

    [Inject]
    protected IStringLocalizer<SufiAccountResource> AccountL { get; set; } = default!;

    [Inject]
    protected ILogger<ResetPassword> Logger { get; set; } = default!;

    [Inject]
    protected NavigationManager Navigation { get; set; } = default!;

    [Inject]
    protected IJSRuntime JsRuntime { get; set; } = default!;

    [SupplyParameterFromQuery]
    public Guid? UserId { get; set; }

    [SupplyParameterFromQuery]
    public string? Token { get; set; }

    private ResetPasswordInputModel _input = new();

    [SupplyParameterFromForm]
    public ResetPasswordInputModel Input
    {
        get => _input;
        set => _input = value;
    }

    protected bool IsTokenValid { get; set; }

    protected bool IsCheckingToken { get; set; } = true;

    protected string? ErrorMessage { get; set; }

    protected bool IsSubmitting { get; set; }

    protected override async Task OnInitializedAsync()
    {
        if (!UserId.HasValue || string.IsNullOrWhiteSpace(Token))
        {
            IsCheckingToken = false;
            ErrorMessage = AccountL["ResetPasswordInvalidLink"];
            return;
        }

        try
        {
            IsTokenValid = await AccountAppService.VerifyPasswordResetTokenAsync(
                new VerifyPasswordResetTokenInput
                {
                    UserId = UserId.Value,
                    ResetToken = Token
                });

            if (!IsTokenValid)
            {
                ErrorMessage = AccountL["ResetPasswordInvalidLink"];
            }
        }
        catch (Exception ex)
        {
            ErrorMessage = AccountUiErrors.LocalizedFailure(
                Logger,
                AccountL,
                ex,
                "ResetPasswordInvalidLink");
        }
        finally
        {
            IsCheckingToken = false;
        }
    }

    protected virtual async Task OnSubmitAsync()
    {
        if (!UserId.HasValue || string.IsNullOrWhiteSpace(Token))
        {
            ErrorMessage = AccountL["ResetPasswordInvalidLink"];
            return;
        }

        await SyncAutofilledFieldsAsync();

        if (string.IsNullOrWhiteSpace(Input.Password) || string.IsNullOrWhiteSpace(Input.ConfirmPassword))
        {
            ErrorMessage = L["PleaseEnterAllFields"];
            return;
        }

        if (!string.Equals(Input.Password, Input.ConfirmPassword, StringComparison.Ordinal))
        {
            ErrorMessage = AccountL["PasswordsDoNotMatch"];
            return;
        }

        IsSubmitting = true;
        ErrorMessage = null;

        try
        {
            await AccountAppService.ResetPasswordAsync(new ResetPasswordDto
            {
                UserId = UserId.Value,
                ResetToken = Token,
                Password = Input.Password
            });

            Navigation.NavigateTo("/account/login?passwordReset=true", forceLoad: true);
        }
        catch (Exception ex)
        {
            ErrorMessage = AccountUiErrors.LocalizedFailure(
                Logger,
                AccountL,
                ex,
                "PasswordResetFailed");
        }
        finally
        {
            IsSubmitting = false;
        }
    }

    public static void ApplyDomValues(ResetPasswordInputModel input, string? password, string? confirmPassword)
    {
        if (string.IsNullOrWhiteSpace(input.Password) && !string.IsNullOrWhiteSpace(password))
        {
            input.Password = password;
        }

        if (string.IsNullOrWhiteSpace(input.ConfirmPassword) && !string.IsNullOrWhiteSpace(confirmPassword))
        {
            input.ConfirmPassword = confirmPassword;
        }
    }

    private async Task SyncAutofilledFieldsAsync()
    {
        try
        {
            var password = await JsRuntime.InvokeAsync<string>("sufiAccountFields.getValue", "Password");
            var confirm = await JsRuntime.InvokeAsync<string>("sufiAccountFields.getValue", "ConfirmPassword");
            ApplyDomValues(Input, password, confirm);
        }
        catch (JSException)
        {
        }
    }

    public class ResetPasswordInputModel
    {
        public string Password { get; set; } = string.Empty;

        public string ConfirmPassword { get; set; } = string.Empty;
    }
}
