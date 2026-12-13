using SufiChain.SufiPlatform.Dashboard.Localization;
using SufiChain.SufiPlatform.Features;
using Volo.Abp.Localization;

namespace SufiChain.SufiPlatform.Dashboard.Features;

public class SufiDashboardFeatureDefinitionProvider : FeatureDefinitionProvider
{
    public override void Define(IFeatureDefinitionContext context)
    {
        var group = context.AddGroup(SufiDashboardFeatures.GroupName, L("Menu:SufiDashboard"));

        AddToggle(group, SufiDashboardFeatures.Enable);
        AddToggle(group, SufiDashboardFeatures.BICatalog);
        AddToggle(group, SufiDashboardFeatures.Shortcuts);
    }

    private static void AddToggle(FeatureGroupDefinition group, string name)
    {
        group.AddFeature(
            name,
            defaultValue: "true",
            displayName: L($"Feature:{name}"),
            description: L($"Feature:{name}.Description"),
            valueType: new ToggleStringValueType());
    }

    private static LocalizableString L(string name)
    {
        return LocalizableString.Create<SufiDashboardResource>(name);
    }
}
