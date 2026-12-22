using System;
using System.Threading;
using System.Threading.Tasks;
using Volo.Abp.Caching;
using Volo.Abp.DependencyInjection;
using Volo.Abp.DistributedLocking;

namespace SufiChain.SufiPlatform.Account.Otp;

public class OtpCodeStore : IOtpCodeStore, ITransientDependency
{
    private const string OtpKeyPrefix = "Account:Otp:";
    private const string RateLimitKeyPrefix = "Account:OtpRate:";
    private const string RateLimitLockPrefix = "Account:OtpRateLock:";
    private const string RegistrationTokenKeyPrefix = "Account:OtpRegToken:";
    private const string RegistrationTokenLockPrefix = "Account:OtpRegTokenLock:";

    protected IDistributedCache<OtpCacheItem> OtpCache { get; }

    protected IDistributedCache<OtpRateLimitCacheItem> RateLimitCache { get; }

    protected IDistributedCache<string> RegistrationTokenCache { get; }

    protected IAbpDistributedLock DistributedLock { get; }

    public OtpCodeStore(
        IDistributedCache<OtpCacheItem> otpCache,
        IDistributedCache<OtpRateLimitCacheItem> rateLimitCache,
        IDistributedCache<string> registrationTokenCache,
        IAbpDistributedLock distributedLock)
    {
        OtpCache = otpCache;
        RateLimitCache = rateLimitCache;
        RegistrationTokenCache = registrationTokenCache;
        DistributedLock = distributedLock;
    }

    public virtual async Task StoreAsync(
        VerificationPurpose purpose,
        VerificationDeliveryChannel channel,
        string identifier,
        OtpCacheItem item,
        int expirationMinutes,
        CancellationToken cancellationToken = default)
    {
        await OtpCache.SetAsync(
            BuildOtpKey(purpose, channel, identifier),
            item,
            new Microsoft.Extensions.Caching.Distributed.DistributedCacheEntryOptions
            {
                AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(expirationMinutes)
            },
            token: cancellationToken);
    }

    public virtual Task<OtpCacheItem?> GetAsync(
        VerificationPurpose purpose,
        VerificationDeliveryChannel channel,
        string identifier,
        CancellationToken cancellationToken = default)
    {
        return OtpCache.GetAsync(BuildOtpKey(purpose, channel, identifier), token: cancellationToken);
    }

    public virtual Task RemoveAsync(
        VerificationPurpose purpose,
        VerificationDeliveryChannel channel,
        string identifier,
        CancellationToken cancellationToken = default)
    {
        return OtpCache.RemoveAsync(BuildOtpKey(purpose, channel, identifier), token: cancellationToken);
    }

    public virtual async Task<bool> TryIncrementRateLimitAsync(
        VerificationPurpose purpose,
        VerificationDeliveryChannel channel,
        string identifier,
        int maxPerHour,
        CancellationToken cancellationToken = default)
    {
        if (maxPerHour <= 0)
        {
            return true;
        }

        var key = BuildRateLimitKey(purpose, channel, identifier);
        await using var handle = await DistributedLock.TryAcquireAsync(
            RateLimitLockPrefix + key,
            TimeSpan.FromSeconds(5),
            cancellationToken);

        if (handle == null)
        {
            return false;
        }

        var cacheItem = await RateLimitCache.GetAsync(key, token: cancellationToken);
        var count = cacheItem?.Count ?? 0;
        if (count >= maxPerHour)
        {
            return false;
        }

        await RateLimitCache.SetAsync(
            key,
            new OtpRateLimitCacheItem { Count = count + 1 },
            new Microsoft.Extensions.Caching.Distributed.DistributedCacheEntryOptions
            {
                AbsoluteExpirationRelativeToNow = TimeSpan.FromHours(1)
            },
            token: cancellationToken);

        return true;
    }

    public virtual async Task<string> CreateRegistrationTokenAsync(
        string email,
        int expirationMinutes,
        CancellationToken cancellationToken = default)
    {
        var token = Guid.NewGuid().ToString("N");
        await RegistrationTokenCache.SetAsync(
            RegistrationTokenKeyPrefix + token,
            NormalizeIdentifier(email),
            new Microsoft.Extensions.Caching.Distributed.DistributedCacheEntryOptions
            {
                AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(expirationMinutes)
            },
            token: cancellationToken);

        return token;
    }

    public virtual async Task<string?> ConsumeRegistrationTokenAsync(
        string registrationToken,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(registrationToken))
        {
            return null;
        }

        var token = registrationToken.Trim();
        var key = RegistrationTokenKeyPrefix + token;
        await using var handle = await DistributedLock.TryAcquireAsync(
            RegistrationTokenLockPrefix + token,
            TimeSpan.FromSeconds(5),
            cancellationToken);

        if (handle == null)
        {
            return null;
        }

        var email = await RegistrationTokenCache.GetAsync(key, token: cancellationToken);
        if (email == null)
        {
            return null;
        }

        await RegistrationTokenCache.RemoveAsync(key, token: cancellationToken);
        return email;
    }

    protected static string BuildOtpKey(
        VerificationPurpose purpose,
        VerificationDeliveryChannel channel,
        string identifier)
    {
        return $"{OtpKeyPrefix}{purpose}:{channel}:{NormalizeIdentifier(identifier)}";
    }

    protected static string BuildRateLimitKey(
        VerificationPurpose purpose,
        VerificationDeliveryChannel channel,
        string identifier)
    {
        return $"{RateLimitKeyPrefix}{purpose}:{channel}:{NormalizeIdentifier(identifier)}";
    }

    protected static string NormalizeIdentifier(string identifier)
    {
        return identifier.Trim().ToLowerInvariant();
    }
}
