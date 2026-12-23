using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Volo.Abp.Caching;
using Volo.Abp.DependencyInjection;
using SufiChain.SufiPlatform.Features;
using Volo.Abp.Guids;
using Volo.Abp.Uow;

namespace SufiChain.SufiPlatform.Features;

public class FeaturesStore : IFeaturesStore, ITransientDependency
{
    protected IDistributedCache<FeatureValueCacheItem> Cache { get; }
    protected IFeatureDefinitionManager FeatureDefinitionManager { get; }
    protected IFeatureValueRepository FeatureValueRepository { get; }
    protected IGuidGenerator GuidGenerator { get; }

    public FeaturesStore(
        IFeatureValueRepository featureValueRepository,
        IGuidGenerator guidGenerator,
        IDistributedCache<FeatureValueCacheItem> cache,
        IFeatureDefinitionManager featureDefinitionManager)
    {
        FeatureValueRepository = featureValueRepository;
        GuidGenerator = guidGenerator;
        Cache = cache;
        FeatureDefinitionManager = featureDefinitionManager;
    }

    [UnitOfWork]
    public virtual async Task<string> GetOrNullAsync(string name, string providerName, string providerKey)
    {
        var cacheItem = await GetCacheItemAsync(name, providerName, providerKey);
        return cacheItem.Value;
    }

    [UnitOfWork]
    public virtual async Task<Dictionary<string, string?>> GetAllAsync(string providerName, string providerKey)
    {
        var values = (await FeatureValueRepository.GetListAsync(providerName, providerKey))
            .GroupBy(item => item.Name)
            .ToDictionary(group => group.Key, group => (string?)group.First().Value);

        var definitions = await FeatureDefinitionManager.GetAllAsync();
        var cacheItems = new List<KeyValuePair<string, FeatureValueCacheItem>>(definitions.Count);
        foreach (var definition in definitions)
        {
            values.TryGetValue(definition.Name, out var value);
            cacheItems.Add(new KeyValuePair<string, FeatureValueCacheItem>(
                CalculateCacheKey(definition.Name, providerName, providerKey),
                new FeatureValueCacheItem(value)));
        }

        await Cache.SetManyAsync(cacheItems, FeatureValueCachePolicy.Create(), considerUow: true);
        return values;
    }

    [UnitOfWork]
    public virtual async Task SetAsync(string name, string value, string providerName, string providerKey)
    {
        var featureValue = await FeatureValueRepository.FindAsync(name, providerName, providerKey);
        if (featureValue == null)
        {
            featureValue = new FeatureValue(GuidGenerator.Create(), name, value, providerName, providerKey);
            await FeatureValueRepository.InsertAsync(featureValue, true);
        }
        else
        {
            featureValue.Value = value;
            await FeatureValueRepository.UpdateAsync(featureValue, true);
        }

        await WriteCacheAsync(CalculateCacheKey(name, providerName, providerKey), new FeatureValueCacheItem(featureValue.Value));
    }

    [UnitOfWork]
    public virtual async Task DeleteAsync(string name, string providerName, string providerKey)
    {
        var featureValues = await FeatureValueRepository.FindAllAsync(name, providerName, providerKey);
        foreach (var featureValue in featureValues)
        {
            await FeatureValueRepository.DeleteAsync(featureValue, true);
            await RemoveCacheAsync(CalculateCacheKey(name, providerName, providerKey));
        }
    }

    protected virtual async Task<FeatureValueCacheItem> GetCacheItemAsync(string name, string providerName, string providerKey)
    {
        var cacheKey = CalculateCacheKey(name, providerName, providerKey);
         var cacheItem = await Cache.GetAsync(cacheKey, considerUow: true);

        if (cacheItem != null)
        {
            return cacheItem;
        }

        cacheItem = new FeatureValueCacheItem(null);

        await SetCacheItemsAsync(providerName, providerKey, name, cacheItem);

        return cacheItem;
    }

    private async Task SetCacheItemsAsync(
        string providerName,
        string providerKey,
        string currentName,
        FeatureValueCacheItem currentCacheItem)
    {
        var featureDefinitions = await FeatureDefinitionManager.GetAllAsync();
        var featuresDictionary = (await FeatureValueRepository.GetListAsync(providerName, providerKey))
            .GroupBy(item => item.Name)
            .ToDictionary(group => group.Key, group => group.First().Value);

        var cacheItems = new List<KeyValuePair<string, FeatureValueCacheItem>>();

        foreach (var featureDefinition in featureDefinitions)
        {
            var featureValue = featuresDictionary.GetOrDefault(featureDefinition.Name);

            cacheItems.Add(
                new KeyValuePair<string, FeatureValueCacheItem>(
                    CalculateCacheKey(featureDefinition.Name, providerName, providerKey),
                    new FeatureValueCacheItem(featureValue)
                )
            );

            if (featureDefinition.Name == currentName)
            {
                currentCacheItem.Value = featureValue;
            }
        }

        await Cache.SetManyAsync(cacheItems, FeatureValueCachePolicy.Create(), considerUow: true);
    }

    protected virtual async Task WriteCacheAsync(string cacheKey, FeatureValueCacheItem cacheItem)
    {
        var options = FeatureValueCachePolicy.Create();
        await Cache.RemoveAsync(cacheKey, considerUow: false);
        await Cache.SetAsync(cacheKey, cacheItem, options, considerUow: false);
        await Cache.SetAsync(cacheKey, cacheItem, options, considerUow: true);
    }

    protected virtual async Task RemoveCacheAsync(string cacheKey)
    {
        await Cache.RemoveAsync(cacheKey, considerUow: false);
        await Cache.RemoveAsync(cacheKey, considerUow: true);
    }

    protected virtual string CalculateCacheKey(string name, string providerName, string providerKey)
    {
        return FeatureValueCacheItem.CalculateCacheKey(name, providerName, providerKey);
    }
}
