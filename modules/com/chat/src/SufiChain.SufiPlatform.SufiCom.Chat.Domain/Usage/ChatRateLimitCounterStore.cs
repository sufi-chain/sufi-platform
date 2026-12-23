using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Caching.Distributed;
using Volo.Abp.Caching;
using Volo.Abp.DependencyInjection;
using Volo.Abp.DistributedLocking;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Usage;

public class ChatRateLimitCounterStore : IChatRateLimitCounterStore, ITransientDependency
{
    protected IDistributedCache<ChatRateLimitCounterCacheItem> Cache { get; }
    protected IAbpDistributedLock DistributedLock { get; }

    public ChatRateLimitCounterStore(
        IDistributedCache<ChatRateLimitCounterCacheItem> cache,
        IAbpDistributedLock distributedLock)
    {
        Cache = cache;
        DistributedLock = distributedLock;
    }

    public virtual async Task<long> IncrementAsync(
        string key,
        TimeSpan window,
        CancellationToken cancellationToken = default)
    {
        var cacheKey = "Chat:RateLimit:" + key;
        IAbpDistributedLockHandle? handle = null;
        for (var attempt = 1; attempt <= 3 && handle == null; attempt++)
        {
            handle = await DistributedLock.TryAcquireAsync(
                cacheKey,
                TimeSpan.FromSeconds(5),
                cancellationToken);
        }

        if (handle == null)
        {
            return long.MaxValue;
        }

        await using (handle)
        {
            var item = await Cache.GetAsync(cacheKey, token: cancellationToken) ?? new ChatRateLimitCounterCacheItem();
            item.Count++;

            await Cache.SetAsync(
                cacheKey,
                item,
                new DistributedCacheEntryOptions
                {
                    AbsoluteExpirationRelativeToNow = window
                },
                token: cancellationToken);

            return item.Count;
        }
    }
}
