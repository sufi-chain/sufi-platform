using Shouldly;
using SufiChain.SufiPlatform.Caching;
using Volo.Abp;
using Xunit;

namespace SufiChain.SufiPlatform.Core.Tests;

public class CacheManagementAppServiceTests : SufiCoreTestBase
{
    [Volo.Abp.Caching.CacheName("CoreTests.CacheManagement")]
    public class CacheManagementCacheItem
    {
        public string Name { get; set; } = string.Empty;
    }

    [Fact]
    public async Task GetList_includes_the_named_cache()
    {
        _ = typeof(CacheManagementCacheItem);
        var service = GetRequiredService<ICacheManagementAppService>();

        var caches = await service.GetListAsync();

        caches.ShouldContain(item => item.CacheName == "CoreTests.CacheManagement");
    }

    [Fact]
    public async Task Revoke_then_lift_round_trips_through_the_management_api()
    {
        _ = typeof(CacheManagementCacheItem);
        var service = GetRequiredService<ICacheManagementAppService>();
        var revocations = GetRequiredService<ICacheRevocationStore>();

        await service.RevokeAsync(new RevokeCacheInput
        {
            CacheName = "CoreTests.CacheManagement",
            Key = "42",
            DurationMinutes = 15
        });

        revocations.IsRevoked("CoreTests.CacheManagement", "42").ShouldBeTrue();
        var listed = await service.GetListAsync();
        listed.Single(item => item.CacheName == "CoreTests.CacheManagement")
            .Revocations.ShouldContain(entry => entry.Key == "42");

        await service.LiftAsync(new LiftCacheRevocationInput
        {
            CacheName = "CoreTests.CacheManagement",
            Key = "42"
        });

        revocations.IsRevoked("CoreTests.CacheManagement", "42").ShouldBeFalse();
    }

    [Fact]
    public async Task Revoke_rejects_an_unknown_cache()
    {
        var service = GetRequiredService<ICacheManagementAppService>();

        var exception = await Should.ThrowAsync<UserFriendlyException>(() =>
            service.RevokeAsync(new RevokeCacheInput
            {
                CacheName = "CoreTests.DoesNotExist",
                DurationMinutes = 15
            }));

        exception.Message.ShouldContain("CoreTests.DoesNotExist");
    }
}
