namespace SufiChain.SufiPlatform.SufiCRM.Contacts.Onboarding;

public static class ContactOnboardingMcpToolNames
{
    public const string SendOtp = "contacts.send_onboarding_otp";
    public const string VerifyOtp = "contacts.verify_onboarding_otp";
    public const string RegisterUser = "contacts.register_onboarded_user";
    public const string Complete = "contacts.complete_onboarding";

    public static IReadOnlyList<string> All { get; } =
    [
        SendOtp,
        VerifyOtp,
        RegisterUser,
        Complete
    ];
}
