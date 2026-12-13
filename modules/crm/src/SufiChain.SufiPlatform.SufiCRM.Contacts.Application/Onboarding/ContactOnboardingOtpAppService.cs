using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using SufiChain.SufiPlatform.Application.Services;
using SufiChain.SufiPlatform.Captcha;
using SufiChain.SufiPlatform.Identity;
using Volo.Abp;

namespace SufiChain.SufiPlatform.SufiCRM.Contacts.Onboarding;

[Authorize]
public class ContactOnboardingOtpAppService : SufiApplicationService, IContactOnboardingOtpAppService
{
    protected IContactOnboardingService Onboarding { get; }

    protected ICaptchaValidator CaptchaValidator { get; }

    protected IOnboardingOtpCaptchaProofStore Proofs { get; }

    public ContactOnboardingOtpAppService(
        IContactOnboardingService onboarding,
        ICaptchaValidator captchaValidator,
        IOnboardingOtpCaptchaProofStore proofs)
    {
        Onboarding = onboarding;
        CaptchaValidator = captchaValidator;
        Proofs = proofs;
        LocalizationResource = typeof(Localization.ContactsResource);
    }

    [AllowAnonymous]
    public virtual async Task SubmitCaptchaAsync(SubmitOnboardingCaptchaInput input)
    {
        var contact = await Onboarding.ResolveContactAsync(input.InvitationToken);
        var result = await CaptchaValidator.ValidateAsync(new CaptchaValidationContext
        {
            Purpose = CaptchaPurpose.OtpSend,
            ChallengeId = input.CaptchaChallengeId,
            Answer = input.CaptchaAnswer,
            Token = input.CaptchaToken
        });
        if (!result.IsValid)
        {
            throw new BusinessException(IdentitySecurityErrorCodes.CaptchaValidationFailed);
        }

        await Proofs.StoreAsync(contact.InvitationToken ?? input.InvitationToken);
    }
}
