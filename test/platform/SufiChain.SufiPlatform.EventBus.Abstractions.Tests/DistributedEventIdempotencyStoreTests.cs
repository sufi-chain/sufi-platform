using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;
using Shouldly;
using SufiChain.SufiPlatform.EventBus;
using Volo.Abp.MultiTenancy;
using Xunit;

namespace SufiChain.SufiPlatform.EventBus.Abstractions.Tests;

public class DistributedEventIdempotencyStoreTests
{
    [Fact]
    public async Task TryBegin_accepts_the_first_claim_and_rejects_the_duplicate()
    {
        var store = CreateStore();
        var eventId = Guid.NewGuid();

        (await store.TryBeginAsync(eventId, tenantId: null, handlerKey: "Inbox")).ShouldBeTrue();
        (await store.TryBeginAsync(eventId, tenantId: null, handlerKey: "Inbox")).ShouldBeFalse();
    }

    [Fact]
    public async Task Different_handler_keys_can_claim_the_same_event()
    {
        var store = CreateStore();
        var eventId = Guid.NewGuid();

        (await store.TryBeginAsync(eventId, tenantId: null, handlerKey: "Inbox")).ShouldBeTrue();
        (await store.TryBeginAsync(eventId, tenantId: null, handlerKey: "Finance")).ShouldBeTrue();
    }

    private static DistributedEventIdempotencyStore CreateStore()
    {
        var cache = new MemoryDistributedCache(Options.Create(new MemoryDistributedCacheOptions()));
        return new DistributedEventIdempotencyStore(cache, new StubCurrentTenant(null));
    }
}
