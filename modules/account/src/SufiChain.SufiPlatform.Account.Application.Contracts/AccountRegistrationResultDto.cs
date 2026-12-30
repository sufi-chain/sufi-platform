using SufiChain.SufiPlatform.Identity;

namespace SufiChain.SufiPlatform.Account;

/// <summary>
/// Registration response. <see cref="PhoneConfirmationToken"/> is set when the new user still needs to confirm a phone.
/// Callers pass that token to the phone confirmation API. They do not pass the user id.
/// <see cref="LoginCompletionToken"/> is set when the new user can sign in immediately.
/// </summary>
public class AccountRegistrationResultDto : IdentityUserDto
{
    public string? PhoneConfirmationToken { get; set; }

    public string? LoginCompletionToken { get; set; }
}
