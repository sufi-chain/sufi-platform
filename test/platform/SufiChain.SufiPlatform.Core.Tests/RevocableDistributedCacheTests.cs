using Shouldly;
using SufiChain.SufiPlatform.Caching;
using Volo.Abp.Caching;
using Xunit;

namespace SufiChain.SufiPlatform.Core.Tests;

public class RevocableDistributedCacheTests : SufiCoreTestBase
{
    [Volo.Abp.Caching.CacheName("CoreTests.Books")]
    public class BookCacheItem
    {
        public string Name { get; set; } = string.Empty;
    }

    [Fact]
    public async Task Revocation_hides_cached_values_from_the_typed_cache()
    {
        var cache = GetRequiredService<Volo.Abp.Caching.IDistributedCache<BookCacheItem>>();
        var revocations = GetRequiredService<ICacheRevocationStore>();
        await cache.SetAsync("42", new BookCacheItem { Name = "Dune" });

        (await cache.GetAsync("42")).ShouldNotBeNull().Name.ShouldBe("Dune");

        await revocations.RevokeAsync("CoreTests.Books", "42", DateTime.UtcNow.AddMinutes(15));

        (await cache.GetAsync("42")).ShouldBeNull();
    }

    [Fact]
    public async Task GetOrAdd_during_revocation_returns_the_factory_value()
    {
        var cache = GetRequiredService<Volo.Abp.Caching.IDistributedCache<BookCacheItem>>();
        var revocations = GetRequiredService<ICacheRevocationStore>();
        await cache.SetAsync("42", new BookCacheItem { Name = "Dune" });
        await revocations.RevokeAsync("CoreTests.Books", "42", DateTime.UtcNow.AddMinutes(15));

        var value = await cache.GetOrAddAsync("42", () => Task.FromResult(new BookCacheItem { Name = "Hyperion" }));

        value.ShouldNotBeNull().Name.ShouldBe("Hyperion");
    }

    [Fact]
    public void Sufi_module_replaces_the_two_generic_distributed_cache()
    {
        var cache = GetRequiredService<Volo.Abp.Caching.IDistributedCache<BookCacheItem, string>>();
        cache.ShouldBeOfType<RevocableDistributedCache<BookCacheItem, string>>();
    }
}
