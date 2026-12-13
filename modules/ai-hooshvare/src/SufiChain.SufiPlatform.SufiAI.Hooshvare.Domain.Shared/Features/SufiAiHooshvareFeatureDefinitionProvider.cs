using Volo.Abp.Features;
using Volo.Abp.Localization;
using Volo.Abp.Validation.StringValues;

namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Features;

public class SufiAiHooshvaresFeatureDefinitionProvider : FeatureDefinitionProvider
{
    public override void Define(IFeatureDefinitionContext context)
    {
        var group = context.AddGroup(SufiAiHooshvaresFeatures.GroupName, L("Menu:SufiAI.Hooshvare"));
        group.AddFeature(SufiAiHooshvaresFeatures.Enable, "true", L("Feature:SufiAI.Hooshvare.Enable"), valueType: new ToggleStringValueType());
        group.AddFeature(SufiAiHooshvaresFeatures.MaxDefinitions, "0", L("Feature:SufiAI.Hooshvare.MaxDefinitions"), valueType: new FreeTextStringValueType(new NumericValueValidator(0)));
        group.AddFeature(SufiAiHooshvaresFeatures.MaxTokensPerTenantPerDay, "0", L("Feature:SufiAI.Hooshvare.MaxTokensPerTenantPerDay"), valueType: new FreeTextStringValueType(new NumericValueValidator(0)));
        group.AddFeature(SufiAiHooshvaresFeatures.Agents, SufiAiHooshvaresFeatures.AgentsDefaultValue, L("Feature:SufiAI.Hooshvare.Agents"), L("Feature:SufiAI.Hooshvare.Agents.Description"), valueType: new ToggleStringValueType());
        group.AddFeature(
            SufiAiHooshvaresFeatures.AgentAccessCeiling,
            SufiAiHooshvaresFeatures.AgentAccessCeilingDefaultValue,
            L("Feature:SufiAI.Hooshvare.AgentAccessCeiling"),
            L("Feature:SufiAI.Hooshvare.AgentAccessCeiling.Description"),
            valueType: new FreeTextStringValueType());
        group.AddFeature(
            SufiAiHooshvaresFeatures.IranMcp,
            SufiAiHooshvaresFeatures.IranMcpDefaultValue,
            L("Feature:SufiAI.IranMcp"),
            L("Feature:SufiAI.IranMcp.Description"),
            valueType: new ToggleStringValueType());
    }

    private static LocalizableString L(string name) => LocalizableString.Create<AIHooshvareResource>(name);
}
