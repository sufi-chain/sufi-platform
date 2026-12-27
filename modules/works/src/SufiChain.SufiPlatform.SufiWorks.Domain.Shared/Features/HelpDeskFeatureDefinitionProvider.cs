using SufiChain.SufiPlatform.SufiWorks.Localization;
using Volo.Abp.Features;
using Volo.Abp.Localization;
using Volo.Abp.Validation.StringValues;

namespace SufiChain.SufiPlatform.SufiWorks.Features;

/// <summary>
/// Defines HelpDesk edition features.
/// </summary>
public class HelpDeskFeatureDefinitionProvider : FeatureDefinitionProvider
{
    public override void Define(IFeatureDefinitionContext context)
    {
        var group = context.AddGroup(HelpDeskFeatures.GroupName, L("Menu:HelpDesk"));

        group.AddFeature(
            HelpDeskFeatures.Names.KnowledgeBase,
            defaultValue: "true",
            displayName: L("Feature:SufiWorks.KnowledgeBase"),
            description: L("Feature:SufiWorks.KnowledgeBase.Description"),
            valueType: new ToggleStringValueType());

        group.AddFeature(
            HelpDeskFeatures.Names.KnowledgeBaseArticleHooshvare,
            defaultValue: "false",
            displayName: L("Feature:SufiWorks.KnowledgeBase.ArticleHooshvare"),
            description: L("Feature:SufiWorks.KnowledgeBase.ArticleHooshvare.Description"),
            valueType: new ToggleStringValueType());

        group.AddFeature(
            HelpDeskFeatures.Names.KnowledgeBaseStorageLocalOnly,
            defaultValue: "false",
            displayName: L("Feature:SufiWorks.KnowledgeBase.Storage.LocalOnly"),
            description: L("Feature:SufiWorks.KnowledgeBase.Storage.LocalOnly.Description"),
            valueType: new ToggleStringValueType());

        group.AddFeature(
            HelpDeskFeatures.Names.KnowledgeBaseStorageGitBacked,
            defaultValue: "false",
            displayName: L("Feature:SufiWorks.KnowledgeBase.Storage.GitBacked"),
            description: L("Feature:SufiWorks.KnowledgeBase.Storage.GitBacked.Description"),
            valueType: new ToggleStringValueType());

        group.AddFeature(
            HelpDeskFeatures.Names.LiveChat,
            defaultValue: "true",
            displayName: L("Feature:SufiWorks.LiveChat"),
            description: L("Feature:SufiWorks.LiveChat.Description"),
            valueType: new ToggleStringValueType());

        group.AddFeature(
            HelpDeskFeatures.Names.LiveChatAiHandoff,
            defaultValue: "true",
            displayName: L("Feature:SufiWorks.LiveChat.AiHandoff"),
            description: L("Feature:SufiWorks.LiveChat.AiHandoff.Description"),
            valueType: new ToggleStringValueType());

        group.AddFeature(
            HelpDeskFeatures.Names.LiveChatWidget,
            defaultValue: "true",
            displayName: L("Feature:SufiWorks.LiveChat.Widget"),
            description: L("Feature:SufiWorks.LiveChat.Widget.Description"),
            valueType: new ToggleStringValueType());

        group.AddFeature(
            HelpDeskFeatures.Names.LiveChatInteractiveIntake,
            defaultValue: "false",
            displayName: L("Feature:SufiWorks.LiveChat.InteractiveIntake"),
            description: L("Feature:SufiWorks.LiveChat.InteractiveIntake.Description"),
            valueType: new ToggleStringValueType());

        group.AddFeature(
            HelpDeskFeatures.Names.Ticketing,
            defaultValue: "true",
            displayName: L("Feature:SufiWorks.Ticketing"),
            description: L("Feature:SufiWorks.Ticketing.Description"),
            valueType: new ToggleStringValueType());

        group.AddFeature(
            HelpDeskFeatures.Names.TicketingAiSuggestions,
            defaultValue: "true",
            displayName: L("Feature:SufiWorks.Ticketing.AiSuggestions"),
            description: L("Feature:SufiWorks.Ticketing.AiSuggestions.Description"),
            valueType: new ToggleStringValueType());

        group.AddFeature(
            HelpDeskFeatures.Names.TicketingDynamicIntake,
            defaultValue: "false",
            displayName: L("Feature:SufiWorks.Ticketing.DynamicIntake"),
            description: L("Feature:SufiWorks.Ticketing.DynamicIntake.Description"),
            valueType: new ToggleStringValueType());

        group.AddFeature(
            HelpDeskFeatures.Names.TicketingInvoicePayment,
            defaultValue: "false",
            displayName: L("Feature:SufiWorks.Ticketing.InvoicePayment"),
            description: L("Feature:SufiWorks.Ticketing.InvoicePayment.Description"),
            valueType: new ToggleStringValueType());

        group.AddFeature(HelpDeskFeatures.Usage.MaxProjects, "0", L("Feature:SufiWorks.Usage.MaxProjects"), valueType: new FreeTextStringValueType(new NumericValueValidator(0)));
        group.AddFeature(HelpDeskFeatures.Usage.MaxTicketsPerMonth, "0", L("Feature:SufiWorks.Usage.MaxTicketsPerMonth"), valueType: new FreeTextStringValueType(new NumericValueValidator(0)));
        group.AddFeature(HelpDeskFeatures.Usage.MaxAgents, "0", L("Feature:SufiWorks.Usage.MaxAgents"), valueType: new FreeTextStringValueType(new NumericValueValidator(0)));
        group.AddFeature(HelpDeskFeatures.Usage.MaxKbArticles, "0", L("Feature:SufiWorks.Usage.MaxKbArticles"), valueType: new FreeTextStringValueType(new NumericValueValidator(0)));
        group.AddFeature(HelpDeskFeatures.Usage.MaxKbStorageMb, "0", L("Feature:SufiWorks.Usage.MaxKbStorageMb"), valueType: new FreeTextStringValueType(new NumericValueValidator(0)));
    }

    private static LocalizableString L(string name)
    {
        return LocalizableString.Create<HelpDeskResource>(name);
    }
}
