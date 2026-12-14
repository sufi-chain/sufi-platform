using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using NSubstitute;
using Shouldly;
using Volo.Abp.Validation.StringValues;
using Xunit;

namespace SufiChain.SufiPlatform.Features;

public class FeatureValueInvalidExceptionTests
{
    [Fact]
    public async Task SetAsync_names_the_feature_and_the_rejected_value()
    {
        const string featureName = "SufiFileManager.Storage.MaxBytes";
        const string rejected = "5368709120";
        var definitions = Substitute.For<IFeatureDefinitionManager>();
        definitions.GetAsync(featureName).Returns(new FeatureDefinition(
            new Volo.Abp.Features.FeatureDefinition(
                featureName,
                defaultValue: "0",
                valueType: new FreeTextStringValueType(new NumericValueValidator(0)))));
        var manager = new FeatureManager(
            Options.Create(new FeaturesOptions()),
            new ServiceCollection().BuildServiceProvider(),
            definitions);

        var error = await Should.ThrowAsync<FeatureValueInvalidException>(() =>
            manager.SetAsync(featureName, rejected, "E", Guid.NewGuid().ToString()));

        error.FeatureName.ShouldBe(featureName);
        error.RejectedValue.ShouldBe(rejected);
        error.Message.ShouldContain(featureName);
        error.Message.ShouldContain(rejected);
        error.Data["FeatureName"].ShouldBe(featureName);
        error.Data["Value"].ShouldBe(rejected);
    }
}
