using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Extensions.Caching.Distributed;
using SufiChain.SufiPlatform.DependencyInjection;
using Volo.Abp.Timing;

namespace SufiChain.SufiPlatform.SufiCMS.Caching;

public interface ICMSCacheStampService
{
    Task<string> GetStampAsync(Guid? tenantId, string bucket);
    Task BumpAsync(Guid? tenantId, string bucket);
    Task BumpManyAsync(Guid? tenantId, IEnumerable<string> buckets);
}

public class CMSCacheStampService : ICMSCacheStampService, ITransientDependency
{
    /// <summary>
    /// Raw distributed-cache prefix. PanelHost adds <c>SufiPlatform:PanelHost:</c> to ABP's generic
    /// cache, and public delivery is served by the platform host, which does not. A stamp written
    /// on the panel was invisible there, so a blog index re-render after the epoch bump still
    /// reused the old post list. This key is the same shape as <c>cms:public-render-epoch</c>.
    /// </summary>
    public const string KeyPrefix = "cms:public-stamp:";

    private readonly IDistributedCache _cache;
    private readonly IClock _clock;

    public CMSCacheStampService(IDistributedCache cache, IClock clock)
    {
        _cache = cache;
        _clock = clock;
    }

    public virtual async Task<string> GetStampAsync(Guid? tenantId, string bucket)
    {
        var key = BuildKey(tenantId, bucket);
        var item = await _cache.GetStringAsync(key);
        if (!string.IsNullOrEmpty(item))
        {
            return item;
        }

        var stamp = CreateStamp();
        await _cache.SetStringAsync(key, stamp);
        return stamp;
    }

    public virtual Task BumpAsync(Guid? tenantId, string bucket)
    {
        return _cache.SetStringAsync(BuildKey(tenantId, bucket), CreateStamp());
    }

    public virtual async Task BumpManyAsync(Guid? tenantId, IEnumerable<string> buckets)
    {
        foreach (var bucket in buckets.Where(x => !string.IsNullOrWhiteSpace(x)).Distinct(StringComparer.OrdinalIgnoreCase))
        {
            await BumpAsync(tenantId, bucket);
        }
    }

    protected virtual string BuildKey(Guid? tenantId, string bucket) =>
        KeyPrefix + (tenantId?.ToString("N") ?? "host") + ":" + bucket;

    protected virtual string CreateStamp() => $"{_clock.Now.Ticks}:{Guid.NewGuid():N}";
}
