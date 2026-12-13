using SufiChain.SufiPlatform.SufiCom.Chat.Localization;
using SufiChain.SufiPlatform.Features;

using Volo.Abp.Localization;
using NumericValueValidator = Volo.Abp.Validation.StringValues.NumericValueValidator;
namespace SufiChain.SufiPlatform.SufiCom.Chat.Features;

public class ChatFeatureDefinitionProvider : FeatureDefinitionProvider
{
    public override void Define(IFeatureDefinitionContext context)
    {
        var group = context.AddGroup(ChatFeatures.GroupName, L("Menu:Chat"));

        AddToggle(group, ChatFeatures.Enable);
        AddToggle(group, ChatFeatures.PublicWidget);
        AddToggle(group, ChatFeatures.Attachments);
        AddToggle(group, ChatFeatures.Realtime);
        AddNonNegativeNumber(group, ChatFeatures.Usage.MaxConcurrentOpenSessions);
        AddNonNegativeNumber(group, ChatFeatures.Usage.MaxMessagesPerTenantPerDay);
        AddNonNegativeNumber(group, ChatFeatures.Retention.MessageRetentionDays);
        AddNonNegativeNumber(group, ChatFeatures.Retention.ClosedSessionRetentionDays);
        AddNonNegativeNumber(group, ChatFeatures.Retention.UsageRecordRetentionDays);
        AddToggle(group, ChatFeatures.Ai.Enable);
        AddToggle(group, ChatFeatures.Ai.UsageGuard);
        AddToggle(group, ChatFeatures.Ai.AnonymousHandoff);
        AddNonNegativeNumber(group, ChatFeatures.AiLimits.MaxTokensPerTenantPerDay);
        AddNonNegativeNumber(group, ChatFeatures.AiLimits.MaxRepliesPerSession);
    }

    protected virtual void AddToggle(FeatureGroupDefinition group, string name)
    {
        group.AddFeature(
            name,
            defaultValue: "true",
            displayName: L($"Feature:{name}"),
            description: L($"Feature:{name}.Description"),
            valueType: new ToggleStringValueType());
    }

    protected virtual void AddNonNegativeNumber(FeatureGroupDefinition group, string name)
    {
        group.AddFeature(
            name,
            defaultValue: "0",
            displayName: L($"Feature:{name}"),
            description: L($"Feature:{name}.Description"),
            valueType: new FreeTextStringValueType(new NumericValueValidator(0)));
    }

    protected static LocalizableString L(string name)
    {
        return LocalizableString.Create<ChatResource>(name);
    }
}
