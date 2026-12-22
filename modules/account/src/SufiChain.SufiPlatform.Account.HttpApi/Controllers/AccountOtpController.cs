using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SufiChain.SufiPlatform.AspNetCore.Mvc.Controllers;
using SufiChain.SufiPlatform.Identity;
using Volo.Abp;

namespace SufiChain.SufiPlatform.Account.Controllers;

[AllowAnonymous]
[Area(AccountRemoteServiceConsts.ModuleName)]
[RemoteService(Name = AccountRemoteServiceConsts.RemoteServiceName)]
[Route("api/account/otp")]
public class AccountOtpController : SufiControllerBase, IAccountOtpAppService
{
    private readonly IAccountOtpAppService _otpAppService;

    public AccountOtpController(IAccountOtpAppService otpAppService)
    {
        _otpAppService = otpAppService;
    }

    [HttpGet]
    [Route("options")]
    public virtual Task<OtpOptionsDto> GetOtpOptionsAsync()
    {
        return _otpAppService.GetOtpOptionsAsync();
    }

    [HttpPost]
    [Route("send-login")]
    public virtual Task<OtpSendResultDto> SendLoginOtpAsync(SendOtpInput input)
    {
        return _otpAppService.SendLoginOtpAsync(input);
    }

    [HttpPost]
    [Route("verify-login")]
    public virtual Task<VerifyLoginOtpResultDto> VerifyLoginOtpAsync(VerifyLoginOtpInput input)
    {
        return _otpAppService.VerifyLoginOtpAsync(input);
    }

    [HttpPost]
    [Route("send-registration")]
    public virtual Task<OtpSendResultDto> SendRegistrationOtpAsync(SendOtpInput input)
    {
        return _otpAppService.SendRegistrationOtpAsync(input);
    }

    [NonAction]
    public virtual Task<OtpSendResultDto> SendVerifiedRegistrationOtpAsync(SendOtpInput input)
    {
        throw new BusinessException(IdentitySecurityErrorCodes.CaptchaValidationFailed);
    }

    [HttpPost]
    [Route("verify-registration")]
    public virtual Task<VerifyRegistrationOtpResultDto> VerifyRegistrationOtpAsync(VerifyOtpInput input)
    {
        return _otpAppService.VerifyRegistrationOtpAsync(input);
    }

    [HttpPost]
    [Route("register")]
    public virtual Task<AccountRegistrationResultDto> RegisterWithOtpAsync(RegisterWithOtpDto input)
    {
        return _otpAppService.RegisterWithOtpAsync(input);
    }
}
