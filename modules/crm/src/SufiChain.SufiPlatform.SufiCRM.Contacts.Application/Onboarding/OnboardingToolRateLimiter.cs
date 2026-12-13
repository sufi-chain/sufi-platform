using System;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Caching.Distributed;
using Volo.Abp;
using Volo.Abp.Caching;
using Volo.Abp.DependencyInjection;

namespace SufiChain.SufiPlatform.SufiCRM.Contacts.Onboarding;

/// <summary>
/// sufi-chain#384 slice 4: fixed-window limits for the anonymous onboarding tools. Agent turns have no
/// HTTP request, so the onboarding session (the invitation token) is the partition, plus the phone for SendOtp.
/// Account's own per-phone cooldown and per-hour limit still apply underneath.
/// </summary>
public class OnboardingToolRateLimiter : ITransientDependency
{
    public static readonly TimeSpan Window = TimeSpan.FromHours(1);

    public const int SendOtpPerSession = 5;
    public const int SendOtpPerPhone = 5;
    public const int VerifyOtpPerSession = 10;
    public const int RegisterPerSession = 5;
    public const int CompletePerSession = 5;

    private const string KeyPrefix = "Crm:OnboardingToolRate:";

    protected IDistributedCache<string> Cache { get; }

    public OnboardingToolRateLimiter(IDistributedCache<string> cache)
    {
        Cache = cache;
    }

    /// <summary>Counts one call for <paramref name="partition"/>; throws once <paramref name="limit"/> is exceeded.</summary>
    public virtual async Task HitAsync(string tool, string partition, int limit, CancellationToken cancellationToken = default)
    {
        var key = KeyPrefix + tool + ":" + Hash(partition);
        var current = await Cache.GetAsync(key, token: cancellationToken);
        var count = int.TryParse(current, out var parsed) ? parsed : 0;
        if (count >= limit)
        {
            throw new BusinessException(ContactsErrorCodes.OnboardingRateLimited)
                .WithData("Tool", tool);
        }

        await Cache.SetAsync(
            key,
            (count + 1).ToString(System.Globalization.CultureInfo.InvariantCulture),
            new DistributedCacheEntryOptions { AbsoluteExpirationRelativeToNow = Window },
            token: cancellationToken);
    }

    internal static string Hash(string value)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes((value ?? string.Empty).Trim()));
        return Convert.ToHexString(bytes);
    }
}
