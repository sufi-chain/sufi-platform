using SufiChain.SufiPlatform.Branding.Localization;
using Volo.Abp.Features;
using Volo.Abp.Localization;
using Volo.Abp.Validation.StringValues;

namespace SufiChain.SufiPlatform.Branding.Features;

public class SufiBrandingFeatureDefinitionProvider : FeatureDefinitionProvider
{
    public override void Define(IFeatureDefinitionContext context)
    {
        var group = context.AddGroup(SufiBrandingFeatures.GroupName, L("Menu:Branding"));
        group.AddFeature(SufiBrandingFeatures.Enable, "true", L("Feature:SufiBranding.Enable"), valueType: new ToggleStringValueType());
        group.AddFeature(SufiBrandingFeatures.CustomDomain, "false", L("Feature:SufiBranding.CustomDomain"), valueType: new ToggleStringValueType());
    }

    private static LocalizableString L(string name) => LocalizableString.Create<SufiBrandingResource>(name);
}
