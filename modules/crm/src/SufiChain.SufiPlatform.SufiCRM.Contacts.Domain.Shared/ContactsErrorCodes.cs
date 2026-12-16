namespace SufiChain.SufiPlatform.SufiCRM.Contacts;

public static class ContactsErrorCodes
{
    public const string Namespace = "SufiChain.SufiPlatform.SufiCRM.Contacts";

    public const string ContactNotFound = Namespace + ":ContactNotFound";
    public const string InvitationNotFound = Namespace + ":InvitationNotFound";
    public const string InvitationExpired = Namespace + ":InvitationExpired";
    public const string InvitationRevoked = Namespace + ":InvitationRevoked";
    public const string InvitationAlreadyOnboarded = Namespace + ":InvitationAlreadyOnboarded";
    public const string PhoneNumberRequired = Namespace + ":PhoneNumberRequired";
    public const string OnboardingRateLimited = Namespace + ":OnboardingRateLimited";
    public const string OnboardingOtpNotVerified = Namespace + ":OnboardingOtpNotVerified";
    public const string OnboardingUserNotRegistered = Namespace + ":OnboardingUserNotRegistered";
    public const string InvitationInboxNotConfigured = Namespace + ":InvitationInboxNotConfigured";
    public const string InvitationPublicOriginMissing = Namespace + ":InvitationPublicOriginMissing";
    public const string InvitationDestinationInvalid = Namespace + ":InvitationDestinationInvalid";
    public const string InvitationTemplateMissingToken = Namespace + ":InvitationTemplateMissingToken";
    /// <summary>HDL-19 / CRM-09: email or SMS was skipped, so the contact stays Not invited.</summary>
    public const string InvitationNotSent = Namespace + ":InvitationNotSent";
}
