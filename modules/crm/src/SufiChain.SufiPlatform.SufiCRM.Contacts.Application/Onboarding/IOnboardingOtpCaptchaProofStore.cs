using System.Threading;
using System.Threading.Tasks;

namespace SufiChain.SufiPlatform.SufiCRM.Contacts.Onboarding;

public interface IOnboardingOtpCaptchaProofStore
{
    Task StoreAsync(string invitationToken, CancellationToken cancellationToken = default);

    Task<bool> TryConsumeAsync(string invitationToken, CancellationToken cancellationToken = default);
}
