using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;
using Shouldly;
using SufiChain.SufiPlatform.Caching;
using Xunit;

namespace SufiChain.SufiPlatform.Core.Tests;

public class CacheRevocationStoreTests
{
    [Fact]
    public async Task Revoke_hides_only_the_named_key()
    {
        var store = CreateStore();

        await store.RevokeAsync("Books", "42", DateTime.UtcNow.AddMinutes(15));

        store.IsRevoked("Books", "42").ShouldBeTrue();
        store.IsRevoked("Books", "7").ShouldBeFalse();
        store.IsRevoked("Authors", "42").ShouldBeFalse();
    }

    [Fact]
    public async Task Cache_wide_revoke_hides_every_key()
    {
        var store = CreateStore();

        await store.RevokeAsync("Books", null, DateTime.UtcNow.AddMinutes(15));

        store.IsRevoked("Books", "42").ShouldBeTrue();
        store.IsRevoked("Books", null).ShouldBeTrue();
    }

    [Fact]
    public async Task Lift_restores_the_revoked_key()
    {
        var store = CreateStore();
        await store.RevokeAsync("Books", "42", DateTime.UtcNow.AddMinutes(15));

        await store.LiftAsync("Books", "42");

        store.IsRevoked("Books", "42").ShouldBeFalse();
    }

    [Fact]
    public async Task Expired_revocations_are_ignored()
    {
        var store = CreateStore();

        await store.RevokeAsync("Books", "42", DateTime.UtcNow.AddMinutes(-1));

        store.IsRevoked("Books", "42").ShouldBeFalse();
        (await store.GetActiveAsync()).ShouldBeEmpty();
    }

    private static CacheRevocationStore CreateStore()
    {
        var cache = new MemoryDistributedCache(Options.Create(new MemoryDistributedCacheOptions()));
        return new CacheRevocationStore(cache);
    }
}
