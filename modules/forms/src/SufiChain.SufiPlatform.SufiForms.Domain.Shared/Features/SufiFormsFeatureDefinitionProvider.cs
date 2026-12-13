using SufiChain.SufiPlatform.Features;
using SufiChain.SufiPlatform.SufiForms.Localization;
using Volo.Abp.Localization;
using Volo.Abp.Validation.StringValues;
using FreeTextStringValueType = SufiChain.SufiPlatform.Features.FreeTextStringValueType;

namespace SufiChain.SufiPlatform.SufiForms.Features;

public class SufiFormsFeatureDefinitionProvider : FeatureDefinitionProvider
{
    public override void Define(IFeatureDefinitionContext context)
    {
        var group = context.AddGroup(SufiFormsFeatures.GroupName, L("Feature:SufiForms"));

        group.AddFeature(
            SufiFormsFeatures.Enable,
            defaultValue: "true",
            displayName: L("Feature:SufiForms.Enable"),
            description: L("Feature:SufiForms.Enable.Description"));

        group.AddFeature(
            SufiFormsFeatures.Export,
            defaultValue: "true",
            displayName: L("Feature:SufiForms.Export"),
            description: L("Feature:SufiForms.Export.Description"));

        group.AddFeature(
            SufiFormsFeatures.Import,
            defaultValue: "true",
            displayName: L("Feature:SufiForms.Import"),
            description: L("Feature:SufiForms.Import.Description"));

        group.AddFeature(
            SufiFormsFeatures.AgentFill,
            defaultValue: "false",
            displayName: L("Feature:SufiForms.AgentFill"),
            description: L("Feature:SufiForms.AgentFill.Description"));

        group.AddFeature(SufiFormsFeatures.MaxForms, "0", L("Feature:SufiForms.MaxForms"), valueType: new FreeTextStringValueType(new NumericValueValidator(0)));
        group.AddFeature(SufiFormsFeatures.MaxRecordsPerForm, "0", L("Feature:SufiForms.MaxRecordsPerForm"), valueType: new FreeTextStringValueType(new NumericValueValidator(0)));
        group.AddFeature(SufiFormsFeatures.MaxSubmissionsPerMonth, "0", L("Feature:SufiForms.MaxSubmissionsPerMonth"), valueType: new FreeTextStringValueType(new NumericValueValidator(0)));
    }

    private static LocalizableString L(string name) =>
        LocalizableString.Create<SufiFormsResource>(name);
}
