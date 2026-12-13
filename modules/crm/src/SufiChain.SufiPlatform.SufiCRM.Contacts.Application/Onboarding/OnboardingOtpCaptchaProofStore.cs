using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Caching.Distributed;
using Volo.Abp.Caching;
using Volo.Abp.DependencyInjection;

namespace SufiChain.SufiPlatform.SufiCRM.Contacts.Onboarding;

public class OnboardingOtpCaptchaProofStore : IOnboardingOtpCaptchaProofStore, ITransientDependency
{
    public const int LifetimeMinutes = 10;

    private const string KeyPrefix = "Crm:OnboardingOtpCaptcha:";

    protected IDistributedCache<string> Cache { get; }

    public OnboardingOtpCaptchaProofStore(IDistributedCache<string> cache)
    {
        Cache = cache;
    }

    public virtual Task StoreAsync(string invitationToken, CancellationToken cancellationToken = default)
    {
        return Cache.SetAsync(
            BuildKey(invitationToken),
            "1",
            new DistributedCacheEntryOptions
            {
                AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(LifetimeMinutes)
            },
            token: cancellationToken);
    }

    public virtual async Task<bool> TryConsumeAsync(string invitationToken, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(invitationToken))
        {
            return false;
        }

        var key = BuildKey(invitationToken);
        var value = await Cache.GetAsync(key, token: cancellationToken);
        if (value == null)
        {
            return false;
        }

        await Cache.RemoveAsync(key, token: cancellationToken);
        return true;
    }

    protected static string BuildKey(string invitationToken)
    {
        return KeyPrefix + invitationToken.Trim();
    }
}
