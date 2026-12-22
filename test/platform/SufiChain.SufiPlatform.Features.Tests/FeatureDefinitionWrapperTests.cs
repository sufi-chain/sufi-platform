using Shouldly;
using SufiChain.SufiPlatform.Features;
using SufiChain.SufiPlatform.FileManager.Features;
using SufiChain.SufiPlatform.Menus.Features;
using SufiChain.SufiPlatform.ShortLinks.Features;
using SufiChain.SufiPlatform.SufiAI.Features;
using SufiChain.SufiPlatform.Tags.Features;
using Xunit;

namespace SufiChain.SufiPlatform.Features.Tests;

public class FeatureDefinitionWrapperTests
{
    [Fact]
    public void Wrapper_adds_a_toggle_feature_and_validates_values()
    {
        var context = new FeatureDefinitionContext(new Volo.Abp.Features.FeatureDefinitionContext());
        var group = context.AddGroup("SufiMenus");
        var feature = group.AddFeature(
            SufiMenusFeatures.Enable,
            defaultValue: "true",
            valueType: new ToggleStringValueType());

        feature.Name.ShouldBe(SufiMenusFeatures.Enable);
        feature.DefaultValue.ShouldBe("true");
        feature.IsValidValue("true").ShouldBeTrue();
        feature.IsValidValue("false").ShouldBeTrue();
        feature.IsValidValue("maybe").ShouldBeFalse();
        context.GetGroupOrNull("SufiMenus").ShouldNotBeNull().Features.Count.ShouldBe(1);
    }

    [Fact]
    public void Shared_feature_name_constants_keep_their_group_prefixes()
    {
        SufiAIFeatures.Enable.ShouldBe("SufiAI.Enable");
        SufiFileManagerFeatures.Storage.MaxBytes.ShouldBe("SufiFileManager.Storage.MaxBytes");
        SufiMenusFeatures.PublicMenus.ShouldBe("SufiMenus.PublicMenus");
        SufiShortLinksFeatures.PublicRedirect.ShouldBe("SufiShortLinks.PublicRedirect");
        SufiTagsFeatures.Relations.ShouldBe("SufiTags.Relations");
    }

    [Fact]
    public void Features_module_depends_on_abp_features()
    {
        var dependsOn = typeof(SufiFeaturesModule)
            .GetCustomAttributes(typeof(Volo.Abp.Modularity.DependsOnAttribute), inherit: false)
            .Cast<Volo.Abp.Modularity.DependsOnAttribute>()
            .SelectMany(attribute => attribute.DependedTypes);

        dependsOn.ShouldContain(typeof(Volo.Abp.Features.AbpFeaturesModule));
    }
}
