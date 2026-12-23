using NSubstitute;
using Shouldly;
using Volo.Abp.EventBus.Distributed;
using Volo.Abp.Guids;
using Xunit;

namespace SufiChain.SufiPlatform.Features;

public class FeatureValueCacheInvalidationTests
{
    [Fact]
    public void Feature_value_cache_entries_expire()
    {
        var options = FeatureValueCachePolicy.Create();

        options.AbsoluteExpirationRelativeToNow.ShouldBe(FeatureValueCachePolicy.AbsoluteExpiration);
        options.AbsoluteExpirationRelativeToNow.ShouldBe(TimeSpan.FromMinutes(10));
    }

    [Fact]
    public async Task Set_writes_the_new_value_immediately_with_an_absolute_expiration()
    {
        var cache = new RecordingDistributedCache<FeatureValueCacheItem>();
        var repository = Substitute.For<IFeatureValueRepository>();
        var store = new FeaturesStore(
            repository,
            Substitute.For<IGuidGenerator>(),
            cache,
            Substitute.For<IFeatureDefinitionManager>());

        await store.SetAsync("Chat.Ai.Enable", "true", "G", null!);

        var key = FeatureValueCacheItem.CalculateCacheKey("Chat.Ai.Enable", "G", null);
        cache.Removes.ShouldContain(remove => remove.Key == key && !remove.ConsiderUow);
        var immediate = cache.Writes.Single(write => write.Key == key && !write.ConsiderUow);
        immediate.Value.Value.ShouldBe("true");
        immediate.Options.ShouldNotBeNull();
        immediate.Options!.AbsoluteExpirationRelativeToNow.ShouldBe(TimeSpan.FromMinutes(10));
        (await cache.GetAsync(key)).ShouldNotBeNull().Value.ShouldBe("true");
    }

    [Fact]
    public async Task Changed_feature_is_removed_immediately_for_null_and_empty_provider_keys()
    {
        var cache = new RecordingDistributedCache<FeatureValueCacheItem>();
        var invalidator = new FeatureValueCacheItemInvalidator(cache, Substitute.For<IDistributedEventBus>());
        var feature = new FeatureValue(Guid.NewGuid(), "Chat.Ai.Enable", "true", "G", null);

        await invalidator.HandleEventAsync(new Volo.Abp.Domain.Entities.Events.EntityChangedEventData<FeatureValue>(feature));

        var nullKey = FeatureValueCacheItem.CalculateCacheKey(feature.Name, feature.ProviderName, null);
        var emptyKey = FeatureValueCacheItem.CalculateCacheKey(feature.Name, feature.ProviderName, "");
        cache.Removes.Select(remove => remove.Key).ShouldContain(nullKey);
        cache.Removes.Select(remove => remove.Key).ShouldContain(emptyKey);
        cache.Removes.ShouldContain(remove => !remove.ConsiderUow);
        cache.Removes.ShouldContain(remove => remove.ConsiderUow);
    }

    [Fact]
    public async Task Local_change_publishes_a_distributed_event_for_every_host()
    {
        var cache = new RecordingDistributedCache<FeatureValueCacheItem>();
        var eventBus = Substitute.For<IDistributedEventBus>();
        var invalidator = new FeatureValueCacheItemInvalidator(cache, eventBus);
        var tenantId = Guid.NewGuid().ToString();
        var feature = new FeatureValue(Guid.NewGuid(), "SufiFileManager.Enable", "false", "T", tenantId);

        await invalidator.HandleEventAsync(new Volo.Abp.Domain.Entities.Events.EntityChangedEventData<FeatureValue>(feature));

        await eventBus.Received(1).PublishAsync(
            Arg.Is<FeatureValueChangedEto>(published =>
                published.Name == feature.Name &&
                published.ProviderName == feature.ProviderName &&
                published.ProviderKey == tenantId));
    }

    [Fact]
    public async Task Distributed_event_drops_a_stale_value_on_another_host()
    {
        var tenantId = Guid.NewGuid().ToString();
        var key = FeatureValueCacheItem.CalculateCacheKey("SufiFileManager.Enable", "T", tenantId);
        var otherHost = new RecordingDistributedCache<FeatureValueCacheItem>();
        await otherHost.SetAsync(key, new FeatureValueCacheItem("true"));

        var invalidator = new FeatureValueCacheItemInvalidator(
            otherHost,
            Substitute.For<IDistributedEventBus>());

        await invalidator.HandleEventAsync(new FeatureValueChangedEto
        {
            Name = "SufiFileManager.Enable",
            ProviderName = "T",
            ProviderKey = tenantId
        });

        (await otherHost.GetAsync(key)).ShouldBeNull();
        otherHost.Removes.ShouldContain(remove => remove.Key == key && !remove.ConsiderUow);
        otherHost.Removes.ShouldContain(remove => remove.Key == key && remove.ConsiderUow);
    }

    [Fact]
    public async Task Host_storage_max_bytes_change_is_visible_without_a_manual_cache_clear()
    {
        const string featureName = "SufiFileManager.Storage.MaxBytes";
        var rows = new List<FeatureValue>();
        var repository = Substitute.For<IFeatureValueRepository>();
        repository.GetListAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(call => rows
                .Where(row =>
                    row.ProviderName == call.ArgAt<string>(0) &&
                    row.ProviderKey == call.ArgAt<string>(1))
                .ToList());

        var definition = new FeatureDefinition(
            new Volo.Abp.Features.FeatureDefinition(featureName, "100000000"));
        var definitions = Substitute.For<IFeatureDefinitionManager>();
        definitions.GetAllAsync().Returns(new List<FeatureDefinition> { definition });

        var cache = new RecordingDistributedCache<FeatureValueCacheItem>();
        var store = new FeaturesStore(
            repository,
            Substitute.For<IGuidGenerator>(),
            cache,
            definitions);
        var invalidator = new FeatureValueCacheItemInvalidator(cache, Substitute.For<IDistributedEventBus>());

        (await store.GetOrNullAsync(featureName, "T", null!)).ShouldBeNull();

        var updated = new FeatureValue(
            Guid.NewGuid(),
            featureName,
            "1073741824",
            "T",
            null);
        rows.Add(updated);
        await invalidator.HandleEventAsync(
            new Volo.Abp.Domain.Entities.Events.EntityChangedEventData<FeatureValue>(updated));

        (await store.GetOrNullAsync(featureName, "T", null!)).ShouldBe("1073741824");
        cache.Removes.Select(remove => remove.Key).ShouldContain(
            FeatureValueCacheItem.CalculateCacheKey(featureName, "T", null));
    }

    [Fact]
    public async Task Duplicate_host_feature_values_do_not_break_cache_fill()
    {
        const string featureName = "SufiFileManager.Storage.MaxBytes";
        var rows = new List<FeatureValue>
        {
            new(Guid.NewGuid(), featureName, "100", "T", null),
            new(Guid.NewGuid(), featureName, "200", "T", null)
        };
        var repository = Substitute.For<IFeatureValueRepository>();
        repository.GetListAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(call => rows
                .Where(row =>
                    row.ProviderName == call.ArgAt<string>(0) &&
                    row.ProviderKey == call.ArgAt<string>(1))
                .ToList());

        var definition = new FeatureDefinition(
            new Volo.Abp.Features.FeatureDefinition(featureName, "100000000"));
        var definitions = Substitute.For<IFeatureDefinitionManager>();
        definitions.GetAllAsync().Returns(new List<FeatureDefinition> { definition });

        var store = new FeaturesStore(
            repository,
            Substitute.For<IGuidGenerator>(),
            new RecordingDistributedCache<FeatureValueCacheItem>(),
            definitions);

        (await store.GetOrNullAsync(featureName, "T", null!)).ShouldBe("100");
    }
}
