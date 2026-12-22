using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Volo.Abp;
using SufiChain.SufiPlatform.Account;
using SufiChain.SufiPlatform.AspNetCore.Mvc.Controllers;
using SufiChain.SufiPlatform.Identity;

namespace SufiChain.SufiPlatform.Account.Controllers;

[Area(AccountRemoteServiceConsts.ModuleName)]
[RemoteService(Name = AccountRemoteServiceConsts.RemoteServiceName)]
[Route("api/account")]
public class AccountController : SufiControllerBase, IAccountAppService
{
    private readonly IAccountAppService _accountAppService;

    public AccountController(IAccountAppService accountAppService)
    {
        _accountAppService = accountAppService;
    }

    [AllowAnonymous]
    [HttpPost]
    [Route("register")]
    public virtual Task<AccountRegistrationResultDto> RegisterAsync(RegisterDto input)
    {
        return _accountAppService.RegisterAsync(input);
    }

    [AllowAnonymous]
    [HttpPost]
    [Route("send-password-reset-code")]
    public virtual Task SendPasswordResetCodeAsync(SendPasswordResetCodeDto input)
    {
        return _accountAppService.SendPasswordResetCodeAsync(input);
    }

    [AllowAnonymous]
    [HttpPost]
    [Route("verify-password-reset-token")]
    public virtual Task<bool> VerifyPasswordResetTokenAsync(VerifyPasswordResetTokenInput input)
    {
        return _accountAppService.VerifyPasswordResetTokenAsync(input);
    }

    [AllowAnonymous]
    [HttpPost]
    [Route("reset-password")]
    public virtual Task ResetPasswordAsync(ResetPasswordDto input)
    {
        return _accountAppService.ResetPasswordAsync(input);
    }

    [AllowAnonymous]
    [HttpPost]
    [Route("send-email-confirmation-token")]
    public virtual Task SendEmailConfirmationTokenAsync(SendEmailConfirmationTokenDto input)
    {
        return _accountAppService.SendEmailConfirmationTokenAsync(input);
    }

    [AllowAnonymous]
    [HttpPost]
    [Route("confirm-email")]
    public virtual Task ConfirmEmailAsync(ConfirmEmailDto input)
    {
        return _accountAppService.ConfirmEmailAsync(input);
    }

    [AllowAnonymous]
    [HttpPost]
    [Route("verify-email-confirmation-token")]
    public virtual Task<bool> VerifyEmailConfirmationTokenAsync(VerifyEmailConfirmationTokenInput input)
    {
        return _accountAppService.VerifyEmailConfirmationTokenAsync(input);
    }

    [AllowAnonymous]
    [HttpGet]
    [Route("phone-confirmation-state")]
    public virtual Task<PhoneConfirmationStateDto> GetPhoneConfirmationStateAsync(string? sessionToken)
    {
        return _accountAppService.GetPhoneConfirmationStateAsync(sessionToken);
    }

    [AllowAnonymous]
    [HttpPost]
    [Route("send-phone-confirmation-code")]
    public virtual Task<OtpSendResultDto> SendPhoneConfirmationCodeAsync(SendPhoneConfirmationCodeDto input)
    {
        return _accountAppService.SendPhoneConfirmationCodeAsync(input);
    }

    [AllowAnonymous]
    [HttpPost]
    [Route("confirm-phone")]
    public virtual Task<ConfirmPhoneNumberResultDto> ConfirmPhoneNumberAsync(ConfirmPhoneNumberDto input)
    {
        return _accountAppService.ConfirmPhoneNumberAsync(input);
    }
}
