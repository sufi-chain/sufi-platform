using SufiChain.SufiPlatform.SufiCMS.Localization;
using Volo.Abp.Features;
using Volo.Abp.Localization;
using Volo.Abp.Validation.StringValues;

namespace SufiChain.SufiPlatform.SufiCMS.Features;

/// <summary>
/// Defines SufiCMS edition features. Uses the ABP-native feature definition path (matching the
/// HelpDesk provider) so LocalizableString resolves unambiguously to
/// Volo.Abp.Localization.LocalizableString.
/// </summary>
public class CMSFeatureDefinitionProvider : FeatureDefinitionProvider
{
    public override void Define(IFeatureDefinitionContext context)
    {
        var group = context.AddGroup(CMSFeatures.GroupName, L("Menu:SufiCMS"));

        AddToggle(group, CMSFeatures.Enable, "true", "Feature:SufiCMS.Enable");
        AddToggle(group, CMSFeatures.EnableBlog, "true", "Feature:SufiCMS.Blog");
        AddToggle(group, CMSFeatures.EnableSeo, "true", "Feature:SufiCMS.Seo");
        AddToggle(group, CMSFeatures.EnableEngagement, "false", "Feature:SufiCMS.Engagement");
        AddToggle(group, CMSFeatures.EnableAnalytics, "true", "Feature:SufiCMS.Analytics");
        AddToggle(group, CMSFeatures.EnableHooshvares, "true", "Feature:SufiCMS.Hooshvare");

        AddNumber(group, CMSFeatures.MaxPages, "0", "Feature:SufiCMS.MaxPages");
        AddNumber(group, CMSFeatures.MaxLocales, "0", "Feature:SufiCMS.MaxLocales");
        AddNumber(group, CMSFeatures.MaxAiImageGenerationsPerMonth, "20", "Feature:SufiCMS.MaxAiImageGenerationsPerMonth");
        AddNumber(group, CMSFeatures.MaxAiPageGenerationsPerDay, "50", "Feature:SufiCMS.MaxAiPageGenerationsPerDay");
    }

    private static void AddToggle(FeatureGroupDefinition group, string name, string defaultValue, string displayKey)
    {
        group.AddFeature(
            name,
            defaultValue: defaultValue,
            displayName: L(displayKey),
            description: L(displayKey + ".Description"),
            valueType: new ToggleStringValueType());
    }

    private static void AddNumber(FeatureGroupDefinition group, string name, string defaultValue, string displayKey)
    {
        group.AddFeature(
            name,
            defaultValue,
            L(displayKey),
            description: L(displayKey + ".Description"),
            valueType: new FreeTextStringValueType(new NumericValueValidator(0)));
    }

    private static LocalizableString L(string name)
    {
        return LocalizableString.Create<SufiCMSResource>(name);
    }
}
