using Microsoft.Extensions.Caching.Distributed;
using Shouldly;
using SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.ETOs;
using SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.EventHandlers;
using SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Search;
using Xunit;

namespace SufiChain.SufiPlatform.SufiWorks.KnowledgeBase;

public class KbPublicRenderCacheInvalidatorTests
{
    [Fact]
    public async Task Unpublish_bumps_the_render_epoch_and_drops_the_article_cache_key()
    {
        var cache = new MemoryDistributedCache();
        var tenantId = Guid.NewGuid();
        var projectId = Guid.NewGuid();
        var articleKey = KBSearchCacheKeys.PublicArticle(tenantId, projectId, "fa", "tickets");
        await cache.SetStringAsync(articleKey, "published-html");

        var handler = new KbPublicRenderCacheInvalidator(cache);
        await handler.HandleEventAsync(new KBArticleUnpublishedEto
        {
            TenantId = tenantId,
            ProjectId = projectId,
            LanguageCode = "fa",
            Slug = "tickets"
        });

        (await cache.GetStringAsync(KbPublicRenderCacheKeys.Epoch)).ShouldBe("1");
        (await cache.GetStringAsync(articleKey)).ShouldBeNull();

        await cache.SetStringAsync(articleKey, "republished-html");
        await handler.HandleEventAsync(new KBArticlePublishedEto
        {
            TenantId = tenantId,
            ProjectId = projectId,
            LanguageCode = "fa",
            Slug = "tickets"
        });

        (await cache.GetStringAsync(KbPublicRenderCacheKeys.Epoch)).ShouldBe("2");
        (await cache.GetStringAsync(articleKey)).ShouldBeNull();
    }

    private sealed class MemoryDistributedCache : IDistributedCache
    {
        private readonly Dictionary<string, byte[]> _values = new(StringComparer.Ordinal);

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
}
