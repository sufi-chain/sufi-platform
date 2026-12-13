using Microsoft.Extensions.Caching.Distributed;
using Volo.Abp.Caching;
using Volo.Abp.DependencyInjection;
using Volo.Abp.MultiTenancy;

namespace SufiChain.SufiPlatform.SufiCom.Chat.AiUsage;

public interface IChatAssistantAvailabilityCache
{
    Task<ChatAssistantAvailabilityDto> GetOrAddAsync(
        Guid? tenantId,
        Func<Task<ChatAssistantAvailabilityDto>> factory);

    Task InvalidateAsync(Guid? tenantId, bool hostWide);

    Task<string> BuildKeyAsync(Guid? tenantId);
}

/// <summary>
/// Snapshot of portal assistant availability. The cache item ignores ABP's tenant prefix so a
/// host-side invalidation can see every tenant key. Tenant isolation is the tenant id inside
/// the key, plus a host stamp that every tenant key includes.
/// </summary>
[Serializable]
[IgnoreMultiTenancy]
public class ChatAssistantAvailabilityCacheItem
{
    public ChatAssistantAvailabilityDto Value { get; set; } = new();
}

[Serializable]
[IgnoreMultiTenancy]
public class ChatAssistantAvailabilityStampCacheItem
{
    public string Stamp { get; set; } = "0";
}

public class ChatAssistantAvailabilityCache : IChatAssistantAvailabilityCache, ITransientDependency
{
    public const string HostScope = "host";
    public const string MissingStamp = "0";

    public static readonly TimeSpan AvailabilityTtl = TimeSpan.FromMinutes(2);
    public static readonly TimeSpan StampTtl = TimeSpan.FromDays(1);

    private readonly IDistributedCache<ChatAssistantAvailabilityCacheItem> _availability;
    private readonly IDistributedCache<ChatAssistantAvailabilityStampCacheItem> _stamps;

    public ChatAssistantAvailabilityCache(
        IDistributedCache<ChatAssistantAvailabilityCacheItem> availability,
        IDistributedCache<ChatAssistantAvailabilityStampCacheItem> stamps)
    {
        _availability = availability;
        _stamps = stamps;
    }

    public virtual async Task<ChatAssistantAvailabilityDto> GetOrAddAsync(
        Guid? tenantId,
        Func<Task<ChatAssistantAvailabilityDto>> factory)
    {
        var key = await BuildKeyAsync(tenantId);
        var cached = await _availability.GetAsync(key, considerUow: false);
        if (cached != null)
        {
            return cached.Value;
        }

        var value = await factory();
        await _availability.SetAsync(
            key,
            new ChatAssistantAvailabilityCacheItem { Value = value },
            CreateAvailabilityOptions(),
            considerUow: false);
        return value;
    }

    public virtual async Task InvalidateAsync(Guid? tenantId, bool hostWide)
    {
        if (hostWide || !tenantId.HasValue)
        {
            await BumpStampAsync(HostStampKey());
        }

        if (tenantId.HasValue)
        {
            await BumpStampAsync(TenantStampKey(tenantId.Value));
        }
    }

    public virtual async Task<string> BuildKeyAsync(Guid? tenantId)
    {
        var hostStamp = await ReadStampAsync(HostStampKey());
        var tenantStamp = tenantId.HasValue
            ? await ReadStampAsync(TenantStampKey(tenantId.Value))
            : MissingStamp;
        return $"chat-assistant-availability:{Scope(tenantId)}:h:{hostStamp}:s:{tenantStamp}";
    }

    public static DistributedCacheEntryOptions CreateAvailabilityOptions()
    {
        return new DistributedCacheEntryOptions
        {
            AbsoluteExpirationRelativeToNow = AvailabilityTtl
        };
    }

    public static string Scope(Guid? tenantId)
    {
        return tenantId.HasValue ? "t:" + tenantId.Value.ToString("D") : HostScope;
    }

    public static string HostStampKey()
    {
        return "chat-assistant-availability:stamp:host";
    }

    public static string TenantStampKey(Guid tenantId)
    {
        return "chat-assistant-availability:stamp:t:" + tenantId.ToString("D");
    }

    private async Task<string> ReadStampAsync(string key)
    {
        var item = await _stamps.GetAsync(key, considerUow: false);
        return string.IsNullOrEmpty(item?.Stamp) ? MissingStamp : item.Stamp;
    }

    private Task BumpStampAsync(string key)
    {
        return _stamps.SetAsync(
            key,
            new ChatAssistantAvailabilityStampCacheItem
            {
                Stamp = Guid.NewGuid().ToString("N")
            },
            new DistributedCacheEntryOptions
            {
                AbsoluteExpirationRelativeToNow = StampTtl
            },
            considerUow: false);
    }
}
