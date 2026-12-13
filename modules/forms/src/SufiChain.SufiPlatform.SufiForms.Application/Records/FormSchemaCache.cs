using Microsoft.Extensions.Caching.Distributed;
using SufiChain.SufiPlatform.SufiForms.Forms;
using Volo.Abp.Caching;
using Volo.Abp.DependencyInjection;

namespace SufiChain.SufiPlatform.SufiForms.Records;

/// <summary>
/// Cache layer for published <see cref="FormDefinition"/> lookups by form key.
/// Invalidated on <see cref="Etos.FormDefinitionPublishedEto"/>.
/// </summary>
public class FormSchemaCache : ITransientDependency
{
    protected IDistributedCache<FormDefinitionCacheItem, string> Cache { get; }
    protected IFormDefinitionRepository Repository { get; }

    public FormSchemaCache(
        IDistributedCache<FormDefinitionCacheItem, string> cache,
        IFormDefinitionRepository repository)
    {
        Cache = cache;
        Repository = repository;
    }

    public virtual async Task<FormDefinition?> GetPublishedAsync(string formKey, CancellationToken cancellationToken = default)
    {
        // For v1 we cache only a marker; the full entity is fetched from DB.
        // A heavier cache (serialized entity) can be added later.
        var definition = await Repository.FindByKeyAsync(formKey, includeDetails: true, cancellationToken);
        return definition?.PublishState == Enums.FormPublishState.Published ? definition : null;
    }

    public virtual async Task InvalidateAsync(string formKey)
    {
        await Cache.RemoveAsync(CacheKey(formKey));
    }

    private static string CacheKey(string formKey) => $"SufiForms.Schema.{formKey}";
}

/// <summary>Lightweight cache entry marker (reserved for future binary-serialized schema).</summary>
public class FormDefinitionCacheItem
{
    public string FormKey { get; set; } = null!;
    public int SchemaVersion { get; set; }
    public DateTime CachedAt { get; set; }
}
