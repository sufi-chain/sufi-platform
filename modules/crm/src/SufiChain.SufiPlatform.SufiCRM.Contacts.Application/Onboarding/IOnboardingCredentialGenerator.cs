namespace SufiChain.SufiPlatform.SufiCRM.Contacts.Onboarding;

public interface IOnboardingCredentialGenerator
{
    Task<string> GeneratePasswordAsync();
}
