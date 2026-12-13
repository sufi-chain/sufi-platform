using System.ComponentModel.DataAnnotations;
using SufiChain.SufiPlatform.Application.Services;

namespace SufiChain.SufiPlatform.SufiCRM.Contacts.Onboarding;

/// <summary>
/// Stores a one-time captcha proof so the onboarding assistant can send a verification code
/// without the model supplying the captcha answer.
/// </summary>
public interface IContactOnboardingOtpAppService : IApplicationService
{
    Task SubmitCaptchaAsync(SubmitOnboardingCaptchaInput input);
}

public class SubmitOnboardingCaptchaInput
{
    [Required]
    public string InvitationToken { get; set; } = string.Empty;

    public string? CaptchaChallengeId { get; set; }

    public string? CaptchaAnswer { get; set; }

    public string? CaptchaToken { get; set; }
}
