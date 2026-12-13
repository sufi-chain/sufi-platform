namespace SufiChain.SufiPlatform.HelpDesk;

public static class HelpDeskPublicAccessHint
{
    public const string StorageKey = "sufi.helpdesk.projects.publicAccessHintDismissed";

    public static bool ShouldShow(bool dismissed, bool anyProjectIsPublic) =>
        !dismissed && !anyProjectIsPublic;
}
