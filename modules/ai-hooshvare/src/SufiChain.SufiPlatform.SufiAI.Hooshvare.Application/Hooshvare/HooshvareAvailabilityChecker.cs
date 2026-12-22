using Volo.Abp.DependencyInjection;
using SufiChain.SufiPlatform.Features;
using SufiChain.SufiPlatform.SufiAI.Hooshvare.Features;

namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;

public class HooshvareAvailabilityChecker : ITransientDependency
{
    protected IFeatureChecker FeatureChecker { get; }

    public HooshvareAvailabilityChecker(IFeatureChecker featureChecker)
    {
        FeatureChecker = featureChecker;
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

        return string.IsNullOrWhiteSpace(definition.RequiredFeatureName)
               || await FeatureChecker.IsEnabledAsync(definition.RequiredFeatureName);
    }
}
