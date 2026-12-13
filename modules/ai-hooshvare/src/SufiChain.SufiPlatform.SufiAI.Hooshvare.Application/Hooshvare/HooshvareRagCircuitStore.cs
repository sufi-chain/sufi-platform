using Microsoft.Extensions.Caching.Distributed;

using Volo.Abp.Caching;

using Volo.Abp.DependencyInjection;

using Volo.Abp.MultiTenancy;



namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;



public interface IHooshvareRagCircuitStore

{

    Task<bool> IsOpenAsync(string workspaceName, CancellationToken cancellationToken = default);



    Task OpenAsync(string workspaceName, string? reason, CancellationToken cancellationToken = default);



    Task CloseAsync(string workspaceName, CancellationToken cancellationToken = default);

}



[CacheName("SufiAIHooshvare.RagCircuit")]

public class HooshvareRagCircuitCacheItem

{

    public string Reason { get; set; } = string.Empty;



    public DateTimeOffset OpenedAt { get; set; }

}



public class HooshvareRagCircuitStore : IHooshvareRagCircuitStore, ITransientDependency

{

    protected IDistributedCache<HooshvareRagCircuitCacheItem> Cache { get; }



    protected ICurrentTenant CurrentTenant { get; }



    public HooshvareRagCircuitStore(

        IDistributedCache<HooshvareRagCircuitCacheItem> cache,

        ICurrentTenant currentTenant)

    {

        Cache = cache;

        CurrentTenant = currentTenant;

    }



    public virtual async Task<bool> IsOpenAsync(string workspaceName, CancellationToken cancellationToken = default)

    {

        var item = await Cache.GetAsync(BuildKey(workspaceName), token: cancellationToken);

        return item != null;

    }



    public virtual async Task OpenAsync(string workspaceName, string? reason, CancellationToken cancellationToken = default)

    {

        await Cache.SetAsync(

            BuildKey(workspaceName),

            new HooshvareRagCircuitCacheItem

            {

                Reason = string.IsNullOrWhiteSpace(reason) ? "RagSearchFailed" : reason.Trim(),

                OpenedAt = DateTimeOffset.UtcNow

            },

            new DistributedCacheEntryOptions

            {

                AbsoluteExpirationRelativeToNow = HooshvareRagRuntimeOptionsDefaults.RagCircuitCooldown

            },

            token: cancellationToken);

    }



    public virtual Task CloseAsync(string workspaceName, CancellationToken cancellationToken = default)

    {

        return Cache.RemoveAsync(BuildKey(workspaceName), token: cancellationToken);

    }



    protected virtual string BuildKey(string workspaceName)

    {

        var tenant = CurrentTenant.Id?.ToString("N") ?? "host";

        var workspace = string.IsNullOrWhiteSpace(workspaceName) ? "_" : workspaceName.Trim();

        return tenant + ":" + workspace;

    }

}

