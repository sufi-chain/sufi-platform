using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Options;
using SufiChain.SufiPlatform.SufiForms.Fill;
using SufiChain.SufiPlatform.SufiForms.Settings;
using Shouldly;
using Volo.Abp;
using Volo.Abp.Caching;
using Volo.Abp.Settings;
using Xunit;

namespace SufiChain.SufiPlatform.SufiForms;

public class FormFillSessionStoreTests
{
    [Fact]
    public async Task A_saved_session_round_trips_with_the_configured_sliding_window()
    {
        var cache = new SlidingFormFillSessionCache();
        var idle = TimeSpan.FromSeconds(10);
        var store = Store(cache, idle);
        var session = Sample();

        await store.SaveAsync(session);
        cache.LastOptions!.SlidingExpiration.ShouldBe(idle);

        var found = await store.FindAsync(session.TenantId, session.Id);
        found.ShouldNotBeNull();
        found!.FormKey.ShouldBe("intake");
        found.Values["AGE"].ShouldBe("30");
        found.Invalid["Note"].ShouldBe("bad");
        found.PendingReplies.Single().Value.ShouldBe("yes");
        found.IdempotencyKey.ShouldBe("fill-1");
    }

    [Fact]
    public async Task An_idle_session_expires_unless_a_read_slides_the_window()
    {
        var cache = new SlidingFormFillSessionCache();
        var store = Store(cache, TimeSpan.FromSeconds(10));
        var session = Sample();
        await store.SaveAsync(session);

        cache.UtcNow = cache.UtcNow.AddSeconds(10);
        (await store.FindAsync(session.TenantId, session.Id)).ShouldBeNull();

        await store.SaveAsync(session);
        cache.UtcNow = cache.UtcNow.AddSeconds(9);
        (await store.FindAsync(session.TenantId, session.Id)).ShouldNotBeNull();
        cache.UtcNow = cache.UtcNow.AddSeconds(9);
        (await store.FindAsync(session.TenantId, session.Id)).ShouldNotBeNull();
        cache.UtcNow = cache.UtcNow.AddSeconds(10);
        (await store.FindAsync(session.TenantId, session.Id)).ShouldBeNull();
    }

    [Fact]
    public async Task Remove_drops_the_session()
    {
        var cache = new SlidingFormFillSessionCache();
        var store = Store(cache, TimeSpan.FromMinutes(5));
        var session = Sample();
        await store.SaveAsync(session);

        await store.RemoveAsync(session.TenantId, session.Id);

        (await store.FindAsync(session.TenantId, session.Id)).ShouldBeNull();
    }

    [Fact]
    public async Task The_setting_supplies_the_idle_timeout_when_options_are_unset()
    {
        var cache = new SlidingFormFillSessionCache();
        var store = new DistributedFormFillSessionStore(
            cache,
            Options.Create(new FormFillSessionCacheOptions()),
            new FixedFormFillSettings((SufiFormsSettings.AgentFillSessionIdleTimeout, "00:00:12")));

        await store.SaveAsync(Sample());

        cache.LastOptions!.SlidingExpiration.ShouldBe(TimeSpan.FromSeconds(12));
    }

    [Fact]
    public async Task A_missing_or_non_positive_timeout_is_rejected()
    {
        var session = Sample();
        var missing = new DistributedFormFillSessionStore(
            new SlidingFormFillSessionCache(),
            Options.Create(new FormFillSessionCacheOptions()),
            new FixedFormFillSettings());
        await Should.ThrowAsync<AbpException>(() => missing.SaveAsync(session));

        var zero = new DistributedFormFillSessionStore(
            new SlidingFormFillSessionCache(),
            Options.Create(new FormFillSessionCacheOptions { IdleTimeout = TimeSpan.Zero }),
            new FixedFormFillSettings((SufiFormsSettings.AgentFillSessionIdleTimeout, "00:10:00")));
        await Should.ThrowAsync<AbpException>(() => zero.SaveAsync(session));

        var unset = new DistributedFormFillSessionStore(
            new SlidingFormFillSessionCache(),
            Options.Create(new FormFillSessionCacheOptions()),
            new FixedFormFillSettings((SufiFormsSettings.AgentFillSessionIdleTimeout, "00:00:00")));
        await Should.ThrowAsync<AbpException>(() => unset.SaveAsync(session));

        TimeSpan.Parse(SufiFormsConsts.DefaultAgentFillSessionIdleTimeout).ShouldBeGreaterThan(TimeSpan.Zero);
    }

    private static DistributedFormFillSessionStore Store(SlidingFormFillSessionCache cache, TimeSpan idle)
    {
        return new DistributedFormFillSessionStore(
            cache,
            Options.Create(new FormFillSessionCacheOptions { IdleTimeout = idle }),
            new FixedFormFillSettings());
    }

    private static FormFillSession Sample()
    {
        return new FormFillSession
        {
            Id = Guid.Parse("11111111-1111-1111-1111-111111111111"),
            TenantId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa"),
            FormKey = "intake",
            Values = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase) { ["age"] = "30" },
            Invalid = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase) { ["note"] = "bad" },
            PendingReplies = [new FormQuickReplyDto { Value = "yes", Label = "yes" }],
            IdempotencyKey = "fill-1"
        };
    }
}

internal sealed class FixedFormFillSettings : ISettingProvider
{
    private readonly Dictionary<string, string?> _values;

    public FixedFormFillSettings(params (string Name, string? Value)[] values)
    {
        _values = values.ToDictionary(item => item.Name, item => item.Value, StringComparer.Ordinal);
    }

    public Task<string?> GetOrNullAsync(string name)
    {
        return Task.FromResult(_values.TryGetValue(name, out var value) ? value : null);
    }

    public async Task<List<SettingValue>> GetAllAsync(string[] names)
    {
        var result = new List<SettingValue>(names.Length);
        foreach (var name in names)
        {
            result.Add(new SettingValue(name, await GetOrNullAsync(name)));
        }

        return result;
    }

    public Task<List<SettingValue>> GetAllAsync() => Task.FromResult(new List<SettingValue>());
}

/// <summary>
/// Cache stand-in that honors sliding expiration against <see cref="UtcNow"/>.
/// </summary>
internal sealed class SlidingFormFillSessionCache : IDistributedCache<FormFillSessionCacheItem>
{
    private readonly Dictionary<string, Entry> _items = new(StringComparer.Ordinal);

    public DateTime UtcNow { get; set; } = new(2026, 10, 30, 12, 0, 0, DateTimeKind.Utc);

    public DistributedCacheEntryOptions? LastOptions { get; private set; }

    public IDistributedCache<FormFillSessionCacheItem, string> InternalCache => this;

    private FormFillSessionCacheItem? Find(string key)
    {
        if (!_items.TryGetValue(key, out var entry))
        {
            return null;
        }

        if (UtcNow >= entry.ExpiresAt)
        {
            _items.Remove(key);
            return null;
        }

        return entry.Item;
    }

    private void Put(string key, FormFillSessionCacheItem value, DistributedCacheEntryOptions? options)
    {
        LastOptions = options;
        var idle = options?.SlidingExpiration;
        var expires = idle is { } span && span > TimeSpan.Zero ? UtcNow + span : DateTime.MaxValue;
        _items[key] = new Entry(value, expires);
    }

    public FormFillSessionCacheItem Get(string key, bool? hideErrors = null, bool considerUow = false) => Find(key)!;

    public Task<FormFillSessionCacheItem?> GetAsync(string key, bool? hideErrors = null, bool considerUow = false, CancellationToken token = default) =>
        Task.FromResult(Find(key));

    public KeyValuePair<string, FormFillSessionCacheItem?>[] GetMany(IEnumerable<string> keys, bool? hideErrors = null, bool considerUow = false) =>
        keys.Select(key => new KeyValuePair<string, FormFillSessionCacheItem?>(key, Find(key))).ToArray();

    public Task<KeyValuePair<string, FormFillSessionCacheItem?>[]> GetManyAsync(IEnumerable<string> keys, bool? hideErrors = null, bool considerUow = false, CancellationToken token = default) =>
        Task.FromResult(GetMany(keys, hideErrors, considerUow));

    public FormFillSessionCacheItem GetOrAdd(string key, Func<FormFillSessionCacheItem> factory, Func<DistributedCacheEntryOptions>? optionsFactory = null, bool? hideErrors = null, bool considerUow = false) =>
        Find(key) ?? factory();

    public async Task<FormFillSessionCacheItem?> GetOrAddAsync(string key, Func<Task<FormFillSessionCacheItem>> factory, Func<DistributedCacheEntryOptions>? optionsFactory = null, bool? hideErrors = null, bool considerUow = false, CancellationToken token = default) =>
        Find(key) ?? await factory();

    public KeyValuePair<string, FormFillSessionCacheItem?>[] GetOrAddMany(IEnumerable<string> keys, Func<IEnumerable<string>, List<KeyValuePair<string, FormFillSessionCacheItem>>> factory, Func<DistributedCacheEntryOptions>? optionsFactory = null, bool? hideErrors = null, bool considerUow = false) =>
        GetMany(keys);

    public Task<KeyValuePair<string, FormFillSessionCacheItem?>[]> GetOrAddManyAsync(IEnumerable<string> keys, Func<IEnumerable<string>, Task<List<KeyValuePair<string, FormFillSessionCacheItem>>>> factory, Func<DistributedCacheEntryOptions>? optionsFactory = null, bool? hideErrors = null, bool considerUow = false, CancellationToken token = default) =>
        Task.FromResult(GetMany(keys));

    public void Refresh(string key, bool? hideErrors = null)
    {
    }

    public Task RefreshAsync(string key, bool? hideErrors = null, CancellationToken token = default) => Task.CompletedTask;

    public void RefreshMany(IEnumerable<string> keys, bool? hideErrors = null)
    {
    }

    public Task RefreshManyAsync(IEnumerable<string> keys, bool? hideErrors = null, CancellationToken token = default) => Task.CompletedTask;

    public void Remove(string key, bool? hideErrors = null, bool considerUow = false) => _items.Remove(key);

    public Task RemoveAsync(string key, bool? hideErrors = null, bool considerUow = false, CancellationToken token = default)
    {
        Remove(key, hideErrors, considerUow);
        return Task.CompletedTask;
    }

    public void RemoveMany(IEnumerable<string> keys, bool? hideErrors = null, bool considerUow = false)
    {
        foreach (var key in keys)
        {
            _items.Remove(key);
        }
    }

    public Task RemoveManyAsync(IEnumerable<string> keys, bool? hideErrors = null, bool considerUow = false, CancellationToken token = default)
    {
        RemoveMany(keys, hideErrors, considerUow);
        return Task.CompletedTask;
    }

    public void Set(string key, FormFillSessionCacheItem value, DistributedCacheEntryOptions? options = null, bool? hideErrors = null, bool considerUow = false) =>
        Put(key, value, options);

    public Task SetAsync(string key, FormFillSessionCacheItem value, DistributedCacheEntryOptions? options = null, bool? hideErrors = null, bool considerUow = false, CancellationToken token = default)
    {
        Set(key, value, options, hideErrors, considerUow);
        return Task.CompletedTask;
    }

    public void SetMany(IEnumerable<KeyValuePair<string, FormFillSessionCacheItem>> items, DistributedCacheEntryOptions? options = null, bool? hideErrors = null, bool considerUow = false)
    {
        foreach (var item in items)
        {
            Put(item.Key, item.Value, options);
        }
    }

    public Task SetManyAsync(IEnumerable<KeyValuePair<string, FormFillSessionCacheItem>> items, DistributedCacheEntryOptions? options = null, bool? hideErrors = null, bool considerUow = false, CancellationToken token = default)
    {
        SetMany(items, options, hideErrors, considerUow);
        return Task.CompletedTask;
    }

    private sealed record Entry(FormFillSessionCacheItem Item, DateTime ExpiresAt);
}
