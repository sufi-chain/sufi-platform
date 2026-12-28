using Volo.Abp.DependencyInjection;
using SufiChain.SufiPlatform.Features;
using SufiChain.SufiPlatform.SufiAI.Hooshvare.Features;
using AbpFeatureDefinitionManager = Volo.Abp.Features.IFeatureDefinitionManager;

namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;

public class HooshvareAvailabilityChecker : ITransientDependency
{
    protected IFeatureChecker FeatureChecker { get; }
    protected AbpFeatureDefinitionManager? FeatureDefinitionManager { get; }

    public HooshvareAvailabilityChecker(IFeatureChecker featureChecker)
    {
        FeatureChecker = featureChecker;
    }

    public HooshvareAvailabilityChecker(
        IFeatureChecker featureChecker,
        AbpFeatureDefinitionManager featureDefinitionManager)
        : this(featureChecker)
    {
        FeatureDefinitionManager = featureDefinitionManager;
    }

    public virtual async Task<bool> IsAvailableAsync(HooshvareDefinition definition)
    {
        if (!definition.IsEnabled)
        {
            return false;
        }

        if (!await FeatureChecker.IsEnabledAsync(SufiAiHooshvaresFeatures.Enable))
        {
            return false;
        }

        if (string.IsNullOrWhiteSpace(definition.RequiredFeatureName))
        {
            return true;
        }

        // A stored definition can name a feature that is no longer defined.
        if (FeatureDefinitionManager != null
            && await FeatureDefinitionManager.GetOrNullAsync(definition.RequiredFeatureName) == null)
        {
            return false;
        }

        return await FeatureChecker.IsEnabledAsync(definition.RequiredFeatureName);
    }
}
