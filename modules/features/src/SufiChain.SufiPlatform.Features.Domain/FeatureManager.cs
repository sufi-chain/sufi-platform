using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using Volo.Abp;
using Volo.Abp.DependencyInjection;
using SufiChain.SufiPlatform.Features;

namespace SufiChain.SufiPlatform.Features;

public class FeatureManager : IFeatureManager, ISingletonDependency
{
    protected IFeatureDefinitionManager FeatureDefinitionManager { get; }
    protected List<IFeaturesProvider> Providers => _lazyProviders.Value;
    protected FeaturesOptions Options { get; }
    protected IStringLocalizerFactory StringLocalizerFactory { get; }

    private readonly Lazy<List<IFeaturesProvider>> _lazyProviders;

    public FeatureManager(
        IOptions<FeaturesOptions> options,
        IServiceProvider serviceProvider,
        IFeatureDefinitionManager featureDefinitionManager,
        IStringLocalizerFactory stringLocalizerFactory)
    {
        FeatureDefinitionManager = featureDefinitionManager;
        StringLocalizerFactory = stringLocalizerFactory;
        Options = options.Value;

        //TODO: Instead, use IServiceScopeFactory and create a scope..?

        _lazyProviders = new Lazy<List<IFeaturesProvider>>(
            () => Options
                .Providers
                .Select(c => serviceProvider.GetRequiredService(c) as IFeaturesProvider)
                .ToList(),
            true
        );
    }

    public virtual async Task<string> GetOrNullAsync(
        string name,
        string providerName,
        string providerKey,
        bool fallback = true)
    {
        Check.NotNull(name, nameof(name));
        Check.NotNull(providerName, nameof(providerName));

        return (await GetOrNullInternalAsync(name, providerName, providerKey, fallback)).Value;
    }

    public virtual async Task<List<FeatureNameValue>> GetAllAsync(
        string providerName,
        string providerKey,
        bool fallback = true)
    {
        return (await GetAllWithProviderAsync(providerName, providerKey, fallback))
            .Select(x => new FeatureNameValue(x.Name, x.Value)).ToList();
    }

    public async Task<FeatureNameValueWithGrantedProvider> GetOrNullWithProviderAsync(string name,
        string providerName, string providerKey, bool fallback = true)
    {
        Check.NotNull(name, nameof(name));
        Check.NotNull(providerName, nameof(providerName));

        return await GetOrNullInternalAsync(name, providerName, providerKey, fallback);
    }

    public async Task<List<FeatureNameValueWithGrantedProvider>> GetAllWithProviderAsync(string providerName,
        string providerKey, bool fallback = true)
    {
        Check.NotNull(providerName, nameof(providerName));

        var featureDefinitions = await FeatureDefinitionManager.GetAllAsync();
        var providers = Enumerable.Reverse(Providers).SkipWhile(c => c.Name != providerName);

        if (!fallback)
        {
            providers = providers.TakeWhile(c => c.Name == providerName);
        }

        var providerList = providers.ToList();
        if (!providerList.Any())
        {
            return new List<FeatureNameValueWithGrantedProvider>();
        }

        var featureValues = new Dictionary<string, FeatureNameValueWithGrantedProvider>();

        foreach (var provider in providerList)
        {
            string? pk = null;
            if (provider.Compatible(providerName))
            {
                pk = providerKey;
            }

            if (provider is FeaturesProvider stored)
            {
                foreach (var pair in await stored.GetAllAsync(pk))
                {
                    if (pair.Value == null || featureValues.ContainsKey(pair.Key))
                    {
                        continue;
                    }

                    featureValues[pair.Key] = new FeatureNameValueWithGrantedProvider(pair.Key, pair.Value)
                    {
                        Provider = new FeatureValueProviderInfo(provider.Name, pk)
                    };
                }

                continue;
            }

            foreach (var feature in featureDefinitions)
            {
                if (featureValues.ContainsKey(feature.Name))
                {
                    continue;
                }

                var value = await provider.GetOrNullAsync(feature, pk);
                if (value == null)
                {
                    continue;
                }

                featureValues[feature.Name] = new FeatureNameValueWithGrantedProvider(feature.Name, value)
                {
                    Provider = new FeatureValueProviderInfo(provider.Name, pk)
                };
            }
        }

        return featureValues.Values.ToList();
    }

    public virtual async Task SetAsync(
        string name,
        string? value,
        string providerName,
        string providerKey,
        bool forceToSet = false)
    {
        Check.NotNull(name, nameof(name));
        Check.NotNull(providerName, nameof(providerName));

        var feature = await FeatureDefinitionManager.GetAsync(name);

        if (!feature.IsValidValue(value))
        {
            throw new FeatureValueInvalidException(feature.DisplayName.Localize(StringLocalizerFactory));
        }

        var providers = Enumerable
            .Reverse(Providers)
            .SkipWhile(p => p.Name != providerName)
            .ToList();

        if (!providers.Any())
        {
            throw new AbpException($"Unknown feature value provider: {providerName}");
        }

        if (providers.Count > 1 && !forceToSet && value != null)
        {
            await using (await providers[0].HandleContextAsync(providerName, providerKey))
            {
                var fallbackValue = await GetOrNullInternalAsync(name, providers[1].Name, null);
                if (string.Equals(fallbackValue.Value, value, StringComparison.OrdinalIgnoreCase))
                {
                    //Clear the value if it's same as it's fallback value
                    value = null;
                }
            }
        }

        providers = providers
            .TakeWhile(p => p.Name == providerName)
            .ToList(); //Getting list for case of there are more than one provider with same providerName

        if (value == null)
        {
            foreach (var provider in providers)
            {
                await provider.ClearAsync(feature, providerKey);
            }
        }
        else
        {
            foreach (var provider in providers)
            {
                await provider.SetAsync(feature, value!, providerKey);
            }
        }
    }

    protected virtual async Task<FeatureNameValueWithGrantedProvider> GetOrNullInternalAsync(
        string name,
        string providerName,
        string providerKey,
        bool fallback = true) //TODO: Fallback is not used
    {
        var feature = await FeatureDefinitionManager.GetAsync(name);
        var providers = Enumerable
            .Reverse(Providers);

        if (providerName != null)
        {
            providers = providers.SkipWhile(c => c.Name != providerName);
        }

        var featureNameValueWithGrantedProvider = new FeatureNameValueWithGrantedProvider(name, null);
        foreach (var provider in providers)
        {
            string? pk = null;
            if (provider.Compatible(providerName))
            {
                pk = providerKey;
            }

            var value = await provider.GetOrNullAsync(feature, pk);
            if (value != null)
            {
                featureNameValueWithGrantedProvider.Value = value;
                featureNameValueWithGrantedProvider.Provider = new FeatureValueProviderInfo(provider.Name, pk);
                break;
            }
        }

        return featureNameValueWithGrantedProvider;
    }

    public virtual async Task DeleteAsync(string providerName, string providerKey)
    {
        var featureNameValues = await GetAllAsync(providerName, providerKey);

        var providers = Enumerable
          .Reverse(Providers)
          .SkipWhile(p => p.Name != providerName)
          .ToList();

        if (!providers.Any())
        {
            return;
        }

        providers = providers
            .TakeWhile(p => p.Name == providerName)
            .ToList(); //Getting list for case of there are more than one provider with same providerName

        foreach (var featureNameValue in featureNameValues)
        {
            var feature = await FeatureDefinitionManager.GetAsync(featureNameValue.Name);

            foreach (var provider in providers)
            {
                await provider.ClearAsync(feature, providerKey);
            }
        }
    }
}
