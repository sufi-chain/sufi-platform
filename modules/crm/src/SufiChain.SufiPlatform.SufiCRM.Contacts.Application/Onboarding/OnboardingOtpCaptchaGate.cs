using System.Threading.Tasks;
using SufiChain.SufiPlatform.Captcha;
using SufiChain.SufiPlatform.Identity;
using Volo.Abp;
using Volo.Abp.DependencyInjection;

namespace SufiChain.SufiPlatform.SufiCRM.Contacts.Onboarding;

/// <summary>
/// Chooses how an onboarding OTP send satisfies the platform captcha check.
/// A stored proof, produced by <see cref="ContactOnboardingOtpAppService"/>, lets the assistant send
/// without putting the captcha answer in the model call.
/// </summary>
public class OnboardingOtpCaptchaGate : ITransientDependency
{
    protected ICaptchaValidator CaptchaValidator { get; }

    protected IOnboardingOtpCaptchaProofStore Proofs { get; }

    public OnboardingOtpCaptchaGate(
        ICaptchaValidator captchaValidator,
        IOnboardingOtpCaptchaProofStore proofs)
    {
        CaptchaValidator = captchaValidator;
        Proofs = proofs;
    }

    public static bool HasCaptchaPayload(SendOnboardingOtpInput input)
    {
        return !string.IsNullOrWhiteSpace(input.CaptchaChallengeId)
            || !string.IsNullOrWhiteSpace(input.CaptchaAnswer)
            || !string.IsNullOrWhiteSpace(input.CaptchaToken);
    }

    /// <summary>
    /// Returns true when the account OTP send should skip its own captcha check
    /// because this gate already consumed a captcha proof.
    /// </summary>
    public virtual async Task<bool> UseVerifiedSendAsync(SendOnboardingOtpInput input)
    {
        if (await Proofs.TryConsumeAsync(input.InvitationToken))
        {
            return true;
        }

        if (HasCaptchaPayload(input))
        {
            return false;
        }

        var result = await CaptchaValidator.ValidateAsync(new CaptchaValidationContext
        {
            Purpose = CaptchaPurpose.OtpSend
        });
        if (result.IsValid)
        {
            return false;
        }

        throw new BusinessException(IdentitySecurityErrorCodes.CaptchaValidationFailed);
    }
}
