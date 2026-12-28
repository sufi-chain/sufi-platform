using NSubstitute;
using Shouldly;
using SufiChain.SufiPlatform.Features;
using Xunit;
using AbpFeatureDefinition = Volo.Abp.Features.FeatureDefinition;
using AbpFeatureDefinitionManager = Volo.Abp.Features.IFeatureDefinitionManager;

namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;

public class HooshvareAvailabilityCheckerTests
{
    [Fact]
    public async Task Undefined_required_feature_makes_the_definition_unavailable()
    {
        var featureChecker = Substitute.For<IFeatureChecker>();
        featureChecker.IsEnabledAsync(Arg.Any<string>()).Returns(true);
        var definitions = Substitute.For<AbpFeatureDefinitionManager>();
        definitions.GetOrNullAsync("Removed.Feature").Returns((AbpFeatureDefinition?)null);
        var checker = new HooshvareAvailabilityChecker(featureChecker, definitions);

        var definition = new HooshvareDefinition(
            Guid.NewGuid(),
            null,
            "Demo",
            "Demo",
            HooshvareKind.Assistant,
            "Demo",
            Guid.NewGuid(),
            "prompt",
            persistChatSession: false,
            key: "Demo:Demo",
            defaultEnabled: true);
        definition.SetRequiredFeatureName("Removed.Feature");

        (await checker.IsAvailableAsync(definition)).ShouldBeFalse();
        await featureChecker.DidNotReceive().IsEnabledAsync("Removed.Feature");
    }
}
