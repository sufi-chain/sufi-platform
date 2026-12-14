using Shouldly;
using SufiChain.SufiPlatform.Features;
using Volo.Abp.Validation.StringValues;
using Xunit;

namespace SufiChain.SufiPlatform.FileManager.Features;

public class FileStorageMaxBytesFeatureTests
{
    [Fact]
    public void Storage_cap_accepts_byte_counts_above_int_max()
    {
        var feature = MaxBytesFeature();
        var aboveIntMax = ((long)int.MaxValue + 1).ToString(System.Globalization.CultureInfo.InvariantCulture);

        new NumericValueValidator(0).IsValid(aboveIntMax).ShouldBeFalse();
        feature.ValueType!.Validator.IsValid(aboveIntMax).ShouldBeTrue();
        feature.ValueType.Validator.IsValid("0").ShouldBeTrue();
        feature.ValueType.Validator.IsValid("5368709120").ShouldBeTrue();
        feature.ValueType.Validator.IsValid("107374182400").ShouldBeTrue();
        feature.ValueType.Validator.IsValid("-1").ShouldBeFalse();
        feature.ValueType.Validator.IsValid("not-a-number").ShouldBeFalse();
        feature.ValueType.Validator.ShouldBeOfType<NonNegativeLongValueValidator>();
    }

    private static Volo.Abp.Features.FeatureDefinition MaxBytesFeature()
    {
        var context = new Volo.Abp.Features.FeatureDefinitionContext();
        new FileManagerFeatureDefinitionProvider().Define(context);
        return context
            .GetGroupOrNull(SufiFileManagerFeatures.GroupName)!
            .GetFeaturesWithChildren()
            .Single(feature => feature.Name == SufiFileManagerFeatures.Storage.MaxBytes);
    }
}
