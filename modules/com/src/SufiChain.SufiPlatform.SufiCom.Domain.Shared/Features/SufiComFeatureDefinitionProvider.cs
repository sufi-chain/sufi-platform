using SufiChain.SufiPlatform.SufiCom.Localization;
using SufiChain.SufiPlatform.Features;
using Volo.Abp.Localization;
using Volo.Abp.Validation.StringValues;
using FreeTextStringValueType = SufiChain.SufiPlatform.Features.FreeTextStringValueType;
using ToggleStringValueType = SufiChain.SufiPlatform.Features.ToggleStringValueType;

namespace SufiChain.SufiPlatform.SufiCom.Features;

/// <summary>
/// Defines Communication Pro edition features.
/// </summary>
public class SufiComFeatureDefinitionProvider : SufiChain.SufiPlatform.Features.FeatureDefinitionProvider
{
    public override void Define(SufiChain.SufiPlatform.Features.IFeatureDefinitionContext context)
    {
        var group = context.AddGroup(SufiComFeatures.GroupName, L("Menu:Communication"));

        group.AddFeature(
            SufiComFeatures.Names.Enable,
            defaultValue: "true",
            displayName: L("Feature:SufiCom.Enable"),
            description: L("Feature:SufiCom.Enable.Description"),
            valueType: new ToggleStringValueType());

        group.AddFeature(
            SufiComFeatures.Names.Sms,
            defaultValue: "true",
            displayName: L("Feature:SufiCom.Sms"),
            description: L("Feature:SufiCom.Sms.Description"),
            valueType: new ToggleStringValueType());

        group.AddFeature(
            SufiComFeatures.Names.Voice,
            defaultValue: "false",
            displayName: L("Feature:SufiCom.Voice"),
            description: L("Feature:SufiCom.Voice.Description"),
            valueType: new ToggleStringValueType());

        group.AddFeature(
            SufiComFeatures.Names.VoiceChannel,
            defaultValue: "true",
            displayName: L("Feature:SufiCom.VoiceChannel"),
            description: L("Feature:SufiCom.VoiceChannel.Description"),
            valueType: new ToggleStringValueType());

        group.AddFeature(
            SufiComFeatures.Names.EmailEnable,
            defaultValue: "false",
            displayName: L("Feature:SufiCom.Email"),
            description: L("Feature:SufiCom.Email.Description"),
            valueType: new ToggleStringValueType());

        group.AddFeature(
            SufiComFeatures.Names.EmailChannel,
            defaultValue: "true",
            displayName: L("Feature:SufiCom.EmailChannel"),
            description: L("Feature:SufiCom.EmailChannel.Description"),
            valueType: new ToggleStringValueType());

        group.AddFeature(
            SufiComFeatures.Names.TelegramChannel,
            defaultValue: "false",
            displayName: L("Feature:SufiCom.TelegramChannel"),
            description: L("Feature:SufiCom.TelegramChannel.Description"),
            valueType: new ToggleStringValueType());

        group.AddFeature(
            SufiComFeatures.Names.TelegramStrictFirstContact,
            defaultValue: "false",
            displayName: L("Feature:SufiCom.TelegramStrictFirstContact"),
            description: L("Feature:SufiCom.TelegramStrictFirstContact.Description"),
            valueType: new ToggleStringValueType());

       group.AddFeature(
           SufiComFeatures.Names.Templates,
            defaultValue: "true",
            displayName: L("Feature:SufiCom.Templates"),
            description: L("Feature:SufiCom.Templates.Description"),
            valueType: new ToggleStringValueType());

        group.AddFeature(
            SufiComFeatures.Names.Inbox,
            defaultValue: "true",
            displayName: L("Feature:SufiCom.Inbox"),
            description: L("Feature:SufiCom.Inbox.Description"),
            valueType: new ToggleStringValueType());

        group.AddFeature(
            SufiComFeatures.Names.Logs,
            defaultValue: "true",
            displayName: L("Feature:SufiCom.Logs"),
            description: L("Feature:SufiCom.Logs.Description"),
            valueType: new ToggleStringValueType());

        group.AddFeature(
            SufiComFeatures.Names.Channels,
            defaultValue: "false",
            displayName: L("Feature:SufiCom.Channels"),
            description: L("Feature:SufiCom.Channels.Description"),
            valueType: new ToggleStringValueType());

        group.AddFeature(
            SufiComFeatures.Usage.MaxSmsPerMonth,
            defaultValue: "0",
            displayName: L("Feature:SufiCom.Usage.MaxSmsPerMonth"),
            description: L("Feature:SufiCom.Usage.MaxSmsPerMonth.Description"),
            valueType: new FreeTextStringValueType(new NumericValueValidator(0)));

        group.AddFeature(
            SufiComFeatures.Usage.MaxEmailPerMonth,
            defaultValue: "0",
            displayName: L("Feature:SufiCom.Usage.MaxEmailPerMonth"),
            description: L("Feature:SufiCom.Usage.MaxEmailPerMonth.Description"),
            valueType: new FreeTextStringValueType(new NumericValueValidator(0)));

        group.AddFeature(
            SufiComFeatures.Usage.MaxVoicePerMonth,
            defaultValue: "0",
            displayName: L("Feature:SufiCom.Usage.MaxVoicePerMonth"),
            description: L("Feature:SufiCom.Usage.MaxVoicePerMonth.Description"),
            valueType: new FreeTextStringValueType(new NumericValueValidator(0)));
    }

    private static LocalizableString L(string name)
    {
        return LocalizableString.Create<SufiComResource>(name);
    }
}
