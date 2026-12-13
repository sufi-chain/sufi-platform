namespace SufiChain.SufiPlatform.SufiCRM.Contacts.Onboarding;

public class SendOnboardingOtpInput
{
    public string InvitationToken { get; set; } = string.Empty;

    /// <summary>
    /// Optional captcha challenge from <c>ICaptchaAppService</c>. The chat omits these fields
    /// and uses a captcha proof stored by <c>IContactOnboardingOtpAppService</c> instead.
    /// </summary>
    public string? CaptchaChallengeId { get; set; }

    public string? CaptchaAnswer { get; set; }

    public string? CaptchaToken { get; set; }
}

public class SendOnboardingOtpResultDto
{
    public bool Sent { get; set; }

    /// <summary>Seconds before the agent may request another code for this contact.</summary>
    public int ResendAfterSeconds { get; set; }
}

public class VerifyOnboardingOtpInput
{
    public string InvitationToken { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
}

public class VerifyOnboardingOtpResultDto
{
    public string RegistrationToken { get; set; } = string.Empty;
}

public class RegisterOnboardedUserInput
{
    public string InvitationToken { get; set; } = string.Empty;
    public string RegistrationToken { get; set; } = string.Empty;
    public string UserName { get; set; } = string.Empty;
    public string? Email { get; set; }
}

public class RegisterOnboardedUserResultDto
{
    public System.Guid UserId { get; set; }
}

public class CompleteOnboardingInput
{
    public string InvitationToken { get; set; } = string.Empty;
    public System.Guid SessionId { get; set; }
    public System.Guid UserId { get; set; }
}
