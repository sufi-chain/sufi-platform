using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Caching.Distributed;
using Volo.Abp;
using Volo.Abp.Caching;
using Volo.Abp.DependencyInjection;

namespace SufiChain.SufiPlatform.SufiCRM.Contacts.Onboarding;

/// <summary>
/// sufi-chain#384 slice 4: ties the onboarding steps to one onboarding session (invitation token).
/// RegisterUser needs a registration token that VerifyOtp issued in this session, and Complete needs
/// the user that RegisterUser created in this session.
/// </summary>
public class OnboardingSessionProofStore : ITransientDependency
{
    public static readonly TimeSpan Lifetime = TimeSpan.FromMinutes(30);

    private const string VerifiedPrefix = "Crm:OnboardingVerified:";
    private const string RegisteredPrefix = "Crm:OnboardingRegistered:";

    protected IDistributedCache<string> Cache { get; }

    public OnboardingSessionProofStore(IDistributedCache<string> cache)
    {
        Cache = cache;
    }

    public virtual Task MarkOtpVerifiedAsync(string invitationToken, string registrationToken, CancellationToken cancellationToken = default)
        => SetAsync(VerifiedPrefix, invitationToken, OnboardingToolRateLimiter.Hash(registrationToken), cancellationToken);

    public virtual async Task EnsureOtpVerifiedAsync(string invitationToken, string registrationToken, CancellationToken cancellationToken = default)
    {
        var stored = await GetAsync(VerifiedPrefix, invitationToken, cancellationToken);
        if (stored is null
            || string.IsNullOrWhiteSpace(registrationToken)
            || !string.Equals(stored, OnboardingToolRateLimiter.Hash(registrationToken), StringComparison.Ordinal))
        {
            throw new BusinessException(ContactsErrorCodes.OnboardingOtpNotVerified);
        }
    }

    public virtual Task MarkRegisteredAsync(string invitationToken, Guid userId, CancellationToken cancellationToken = default)
        => SetAsync(RegisteredPrefix, invitationToken, userId.ToString("N"), cancellationToken);

    public virtual async Task EnsureRegisteredAsync(string invitationToken, Guid userId, CancellationToken cancellationToken = default)
    {
        var stored = await GetAsync(RegisteredPrefix, invitationToken, cancellationToken);
        if (stored is null || !string.Equals(stored, userId.ToString("N"), StringComparison.Ordinal))
        {
            throw new BusinessException(ContactsErrorCodes.OnboardingUserNotRegistered);
        }
    }

    protected virtual Task SetAsync(string prefix, string invitationToken, string value, CancellationToken cancellationToken)
        => Cache.SetAsync(
            prefix + OnboardingToolRateLimiter.Hash(invitationToken),
            value,
            new DistributedCacheEntryOptions { AbsoluteExpirationRelativeToNow = Lifetime },
            token: cancellationToken);

    protected virtual async Task<string?> GetAsync(string prefix, string invitationToken, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(invitationToken))
        {
            return null;
        }

        return await Cache.GetAsync(prefix + OnboardingToolRateLimiter.Hash(invitationToken), token: cancellationToken);
    }
}
