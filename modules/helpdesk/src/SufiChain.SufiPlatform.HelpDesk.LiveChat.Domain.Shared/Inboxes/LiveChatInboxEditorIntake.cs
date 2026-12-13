namespace SufiChain.SufiPlatform.HelpDesk.LiveChat.Inboxes;

/// <summary>
/// Inbox editor rules for the language step. The visitor picker stays off unless the
/// tenant feature is on and at least one language is offered.
/// </summary>
public static class LiveChatInboxEditorIntake
{
    public const string FeatureOffHintKey = "LiveChat:InteractiveIntakeFeatureOff";

    public const string LanguagesRequiredKey = "LiveChat:LanguageStepRequiresLanguage";

    public static bool ControlsEnabled(bool interactiveIntakeFeature) => interactiveIntakeFeature;

    public static bool BlockSaveForMissingLanguages(
        bool interactiveIntakeFeature,
        bool languageStepEnabled,
        int offeredLanguageCount) =>
        interactiveIntakeFeature && languageStepEnabled && offeredLanguageCount == 0;
}
