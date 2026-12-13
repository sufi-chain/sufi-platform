using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SufiChain.SufiPlatform.AspNetCore.Mvc.Controllers;
using SufiChain.SufiPlatform.SufiCRM.Contacts.Onboarding;
using Volo.Abp;

namespace SufiChain.SufiPlatform.SufiCRM.Contacts.Controllers;

[Area(ContactsAreaNames.ModuleName)]
[RemoteService(Name = ContactsAreaNames.ModuleName)]
[Route("api/crm/contacts/onboarding")]
public class ContactOnboardingOtpController : SufiControllerBase, IContactOnboardingOtpAppService
{
    private readonly IContactOnboardingOtpAppService _onboardingOtpAppService;

    public ContactOnboardingOtpController(IContactOnboardingOtpAppService onboardingOtpAppService)
    {
        _onboardingOtpAppService = onboardingOtpAppService;
    }

    [AllowAnonymous]
    [HttpPost]
    [Route("captcha")]
    public virtual Task SubmitCaptchaAsync(SubmitOnboardingCaptchaInput input)
    {
        return _onboardingOtpAppService.SubmitCaptchaAsync(input);
    }
}
