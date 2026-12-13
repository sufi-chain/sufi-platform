using Microsoft.Extensions.Caching.Distributed;

using Volo.Abp.Caching;

using Volo.Abp.DependencyInjection;

using Volo.Abp.MultiTenancy;



namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;



public interface IHooshvareSessionMemoryStore

{

    Task<string?> GetAsync(Guid hooshvareId, Guid sessionId, CancellationToken cancellationToken = default);



    Task SetAsync(Guid hooshvareId, Guid sessionId, string memory, CancellationToken cancellationToken = default);

    Task RemoveAsync(Guid hooshvareId, Guid sessionId, CancellationToken cancellationToken = default);

}



[CacheName("SufiAIHooshvare.SessionMemory")]

public class HooshvareSessionMemoryCacheItem

{

    public string Memory { get; set; } = string.Empty;

}



public class HooshvareSessionMemoryStore : IHooshvareSessionMemoryStore, ITransientDependency

{

    protected IDistributedCache<HooshvareSessionMemoryCacheItem> Cache { get; }



    protected ICurrentTenant CurrentTenant { get; }



    public HooshvareSessionMemoryStore(

        IDistributedCache<HooshvareSessionMemoryCacheItem> cache,

        ICurrentTenant currentTenant)

    {

        Cache = cache;

        CurrentTenant = currentTenant;

    }



    public virtual async Task<string?> GetAsync(

        Guid hooshvareId,

        Guid sessionId,

        CancellationToken cancellationToken = default)

    {

        var item = await Cache.GetAsync(BuildKey(hooshvareId, sessionId), token: cancellationToken);

        return string.IsNullOrWhiteSpace(item?.Memory) ? null : item.Memory;

    }



    public virtual async Task SetAsync(

        Guid hooshvareId,

        Guid sessionId,

        string memory,

        CancellationToken cancellationToken = default)

    {

        var text = HooshvareRagRuntimeOptionsDefaults.CapSessionMemory(memory);

        if (string.IsNullOrWhiteSpace(text))

        {

            return;

        }



        await Cache.SetAsync(

            BuildKey(hooshvareId, sessionId),

            new HooshvareSessionMemoryCacheItem { Memory = text },

            new DistributedCacheEntryOptions

            {

                SlidingExpiration = HooshvareRagRuntimeOptionsDefaults.SessionMemorySlidingExpiration

            },

            token: cancellationToken);

    }



    public virtual Task RemoveAsync(

        Guid hooshvareId,

        Guid sessionId,

        CancellationToken cancellationToken = default)

    {

        return Cache.RemoveAsync(BuildKey(hooshvareId, sessionId), token: cancellationToken);

    }



    protected virtual string BuildKey(Guid hooshvareId, Guid sessionId)

    {

        var tenant = CurrentTenant.Id?.ToString("N") ?? "host";

        return $"{tenant}:{hooshvareId:N}:{sessionId:N}";

    }

}

