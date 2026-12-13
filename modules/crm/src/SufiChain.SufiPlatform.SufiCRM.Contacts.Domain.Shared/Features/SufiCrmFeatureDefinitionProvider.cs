using SufiChain.SufiPlatform.SufiCRM.Contacts.Localization;
using SufiChain.SufiPlatform.SufiCRM.Features;
using SufiChain.SufiPlatform.SufiCRM.Localization;
using Volo.Abp.Features;
using Volo.Abp.Localization;
using Volo.Abp.Validation.StringValues;

namespace SufiChain.SufiPlatform.SufiCRM.Contacts.Features;

public class SufiCrmFeatureDefinitionProvider : FeatureDefinitionProvider
{
    public override void Define(IFeatureDefinitionContext context)
    {
        var group = context.AddGroup(SufiCrmFeatures.GroupName, L("Menu:SufiCRM"));
        group.AddFeature(SufiCrmFeatures.Enable, "true", L("Feature:SufiCRM.Enable"), valueType: new ToggleStringValueType());
        group.AddFeature(SufiCrmFeatures.OnboardingHooshvare, "true", L("Feature:SufiCRM.OnboardingHooshvare"), valueType: new ToggleStringValueType());
        group.AddFeature(
            SufiCrmFeatures.ChannelSenderMatch,
            defaultValue: "false",
            displayName: L("Feature:SufiCRM.ChannelSenderMatch"),
            description: L("Feature:SufiCRM.ChannelSenderMatch.Description"),
            valueType: new ToggleStringValueType());
        group.AddFeature(SufiCrmFeatures.MaxContacts, "0", L("Feature:SufiCRM.MaxContacts"), valueType: new FreeTextStringValueType(new NumericValueValidator(0)));
        group.AddFeature(SufiCrmFeatures.MaxInvitationsPerMonth, "0", L("Feature:SufiCRM.MaxInvitationsPerMonth"), valueType: new FreeTextStringValueType(new NumericValueValidator(0)));
        group.AddFeature(
            SufiCrmDealFeatures.Enable,
            defaultValue: "false",
            displayName: LocalizableString.Create<CrmResource>("Feature:SufiCRM.Deals.Enable"),
            valueType: new ToggleStringValueType());
    }

    private static LocalizableString L(string name) => LocalizableString.Create<ContactsResource>(name);
}
