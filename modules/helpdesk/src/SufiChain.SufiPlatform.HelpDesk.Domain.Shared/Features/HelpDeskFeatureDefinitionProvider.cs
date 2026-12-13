using SufiChain.SufiPlatform.HelpDesk.Localization;
using Volo.Abp.Features;
using Volo.Abp.Localization;
using Volo.Abp.Validation.StringValues;

namespace SufiChain.SufiPlatform.HelpDesk.Features;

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
            displayName: L("Feature:SufiHelpDesk.KnowledgeBase"),
            description: L("Feature:SufiHelpDesk.KnowledgeBase.Description"),
            valueType: new ToggleStringValueType());

        group.AddFeature(
            HelpDeskFeatures.Names.KnowledgeBaseArticleHooshvare,
            defaultValue: "false",
            displayName: L("Feature:SufiHelpDesk.KnowledgeBase.ArticleHooshvare"),
            description: L("Feature:SufiHelpDesk.KnowledgeBase.ArticleHooshvare.Description"),
            valueType: new ToggleStringValueType());

        group.AddFeature(
            HelpDeskFeatures.Names.KnowledgeBaseStorageLocalOnly,
            defaultValue: "false",
            displayName: L("Feature:SufiHelpDesk.KnowledgeBase.Storage.LocalOnly"),
            description: L("Feature:SufiHelpDesk.KnowledgeBase.Storage.LocalOnly.Description"),
            valueType: new ToggleStringValueType());

        group.AddFeature(
            HelpDeskFeatures.Names.KnowledgeBaseStorageGitBacked,
            defaultValue: "false",
            displayName: L("Feature:SufiHelpDesk.KnowledgeBase.Storage.GitBacked"),
            description: L("Feature:SufiHelpDesk.KnowledgeBase.Storage.GitBacked.Description"),
            valueType: new ToggleStringValueType());

        group.AddFeature(
            HelpDeskFeatures.Names.LiveChat,
            defaultValue: "true",
            displayName: L("Feature:SufiHelpDesk.LiveChat"),
            description: L("Feature:SufiHelpDesk.LiveChat.Description"),
            valueType: new ToggleStringValueType());

        group.AddFeature(
            HelpDeskFeatures.Names.LiveChatAiHandoff,
            defaultValue: "true",
            displayName: L("Feature:SufiHelpDesk.LiveChat.AiHandoff"),
            description: L("Feature:SufiHelpDesk.LiveChat.AiHandoff.Description"),
            valueType: new ToggleStringValueType());

        group.AddFeature(
            HelpDeskFeatures.Names.LiveChatWidget,
            defaultValue: "true",
            displayName: L("Feature:SufiHelpDesk.LiveChat.Widget"),
            description: L("Feature:SufiHelpDesk.LiveChat.Widget.Description"),
            valueType: new ToggleStringValueType());

        group.AddFeature(
            HelpDeskFeatures.Names.LiveChatInteractiveIntake,
            defaultValue: "false",
            displayName: L("Feature:SufiHelpDesk.LiveChat.InteractiveIntake"),
            description: L("Feature:SufiHelpDesk.LiveChat.InteractiveIntake.Description"),
            valueType: new ToggleStringValueType());

        group.AddFeature(
            HelpDeskFeatures.Names.Ticketing,
            defaultValue: "true",
            displayName: L("Feature:SufiHelpDesk.Ticketing"),
            description: L("Feature:SufiHelpDesk.Ticketing.Description"),
            valueType: new ToggleStringValueType());

        group.AddFeature(
            HelpDeskFeatures.Names.TicketingAiSuggestions,
            defaultValue: "true",
            displayName: L("Feature:SufiHelpDesk.Ticketing.AiSuggestions"),
            description: L("Feature:SufiHelpDesk.Ticketing.AiSuggestions.Description"),
            valueType: new ToggleStringValueType());

        group.AddFeature(
            HelpDeskFeatures.Names.TicketingDynamicIntake,
            defaultValue: "false",
            displayName: L("Feature:SufiHelpDesk.Ticketing.DynamicIntake"),
            description: L("Feature:SufiHelpDesk.Ticketing.DynamicIntake.Description"),
            valueType: new ToggleStringValueType());

        group.AddFeature(
            HelpDeskFeatures.Names.TicketingInvoicePayment,
            defaultValue: "false",
            displayName: L("Feature:SufiHelpDesk.Ticketing.InvoicePayment"),
            description: L("Feature:SufiHelpDesk.Ticketing.InvoicePayment.Description"),
            valueType: new ToggleStringValueType());

        group.AddFeature(HelpDeskFeatures.Usage.MaxProjects, "0", L("Feature:SufiHelpDesk.Usage.MaxProjects"), valueType: new FreeTextStringValueType(new NumericValueValidator(0)));
        group.AddFeature(HelpDeskFeatures.Usage.MaxTicketsPerMonth, "0", L("Feature:SufiHelpDesk.Usage.MaxTicketsPerMonth"), valueType: new FreeTextStringValueType(new NumericValueValidator(0)));
        group.AddFeature(HelpDeskFeatures.Usage.MaxAgents, "0", L("Feature:SufiHelpDesk.Usage.MaxAgents"), valueType: new FreeTextStringValueType(new NumericValueValidator(0)));
        group.AddFeature(HelpDeskFeatures.Usage.MaxKbArticles, "0", L("Feature:SufiHelpDesk.Usage.MaxKbArticles"), valueType: new FreeTextStringValueType(new NumericValueValidator(0)));
        group.AddFeature(HelpDeskFeatures.Usage.MaxKbStorageMb, "0", L("Feature:SufiHelpDesk.Usage.MaxKbStorageMb"), valueType: new FreeTextStringValueType(new NumericValueValidator(0)));
    }

    private static LocalizableString L(string name)
    {
        return LocalizableString.Create<HelpDeskResource>(name);
    }
}
