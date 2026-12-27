namespace SufiChain.SufiPlatform.SufiWorks;

public static class SufiWorksPublicAccessHint
{
    public const string StorageKey = "sufi.helpdesk.projects.publicAccessHintDismissed";

    public static bool ShouldShow(bool dismissed, bool anyProjectIsPublic) =>
        !dismissed && !anyProjectIsPublic;
}
