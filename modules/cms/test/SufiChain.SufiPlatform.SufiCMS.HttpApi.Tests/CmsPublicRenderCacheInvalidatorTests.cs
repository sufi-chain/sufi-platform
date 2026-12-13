using Microsoft.Extensions.Caching.Distributed;
using Shouldly;
using SufiChain.SufiPlatform.SufiCMS.Caching;
using Volo.Abp.Timing;
using Xunit;

namespace SufiChain.SufiPlatform.SufiCMS;

public class CmsPublicRenderCacheInvalidatorTests
{
    [Fact]
    public async Task Publish_update_unpublish_and_delete_bump_the_render_epoch()
    {
        var cache = new MemoryDistributedCache();
        var handler = new CmsPublicRenderCacheInvalidator(cache);
        var pageId = Guid.NewGuid();

        await handler.HandleEventAsync(new CMSContentPublishedEto { PageId = pageId, Kind = PageKind.Post, Slug = "hello" });
        (await cache.GetStringAsync(CmsPublicRenderCacheKeys.Epoch)).ShouldBe("1");

        await handler.HandleEventAsync(new SufiCMSContentChangedEto { PageId = pageId });
        (await cache.GetStringAsync(CmsPublicRenderCacheKeys.Epoch)).ShouldBe("2");

        await handler.HandleEventAsync(new CMSContentUnpublishedEto { PageId = pageId, Kind = PageKind.Post, Slug = "hello" });
        (await cache.GetStringAsync(CmsPublicRenderCacheKeys.Epoch)).ShouldBe("3");

        await handler.HandleEventAsync(new CMSContentDeletedEto { PageId = pageId, Kind = PageKind.Page, Slug = "about" });
        (await cache.GetStringAsync(CmsPublicRenderCacheKeys.Epoch)).ShouldBe("4");
    }

    [Theory]
    [InlineData("/en/blog/hello", true)]
    [InlineData("/blog/hello", true)]
    [InlineData("/en/p/about", true)]
    [InlineData("/p/about", true)]
    [InlineData("/en/blog", false)]
    [InlineData("/blog", false)]
    [InlineData("/en", false)]
    [InlineData("/", false)]
    public void Documents_are_page_and_post_urls(string path, bool document)
    {
        CmsPublicPath.IsDocument(path).ShouldBe(document);
    }

    [Fact]
    public async Task Post_stamp_is_stored_on_the_shared_raw_key()
    {
        var cache = new MemoryDistributedCache();
        var stamps = new CMSCacheStampService(cache, new FixedClock(new DateTime(2026, 11, 11, 0, 0, 0, DateTimeKind.Utc)));

        var first = await stamps.GetStampAsync(null, CMSCacheBuckets.Posts);
        (await cache.GetStringAsync(CMSCacheStampService.KeyPrefix + "host:posts")).ShouldBe(first);
        foreach (var key in cache.Keys)
        {
            key.ShouldNotContain("PanelHost");
        }

        await stamps.BumpAsync(null, CMSCacheBuckets.Posts);
        var second = await stamps.GetStampAsync(null, CMSCacheBuckets.Posts);
        second.ShouldNotBe(first);
        (await cache.GetStringAsync(CMSCacheStampService.KeyPrefix + "host:posts")).ShouldBe(second);
    }

    private sealed class MemoryDistributedCache : IDistributedCache
    {
        private readonly Dictionary<string, byte[]> _values = new(StringComparer.Ordinal);

        public IReadOnlyCollection<string> Keys => _values.Keys;

        public byte[]? Get(string key) => _values.TryGetValue(key, out var value) ? value : null;

        public Task<byte[]?> GetAsync(string key, CancellationToken token = default) => Task.FromResult(Get(key));

        public void Refresh(string key)
        {
        }

        public Task RefreshAsync(string key, CancellationToken token = default) => Task.CompletedTask;

        public void Remove(string key) => _values.Remove(key);

        public Task RemoveAsync(string key, CancellationToken token = default)
        {
            Remove(key);
            return Task.CompletedTask;
        }

        public void Set(string key, byte[] value, DistributedCacheEntryOptions options) => _values[key] = value;

        public Task SetAsync(string key, byte[] value, DistributedCacheEntryOptions options, CancellationToken token = default)
        {
            Set(key, value, options);
            return Task.CompletedTask;
        }
    }

    private sealed class FixedClock : IClock
    {
        public FixedClock(DateTime now) => Now = now;
        public DateTime Now { get; set; }
        public DateTimeKind Kind => DateTimeKind.Utc;
        public bool SupportsMultipleTimezone => false;
        public DateTime Normalize(DateTime dateTime) => dateTime;
        public DateTime ConvertToUserTime(DateTime utcDateTime) => utcDateTime;
        public DateTimeOffset ConvertToUserTime(DateTimeOffset dateTimeOffset) => dateTimeOffset;
        public DateTime ConvertToUtc(DateTime dateTime) => dateTime;
    }
}
