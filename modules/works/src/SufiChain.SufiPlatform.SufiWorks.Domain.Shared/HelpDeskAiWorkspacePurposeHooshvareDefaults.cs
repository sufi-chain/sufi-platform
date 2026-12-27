namespace SufiChain.SufiPlatform.SufiWorks;

using SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;

/// <summary>
/// Default platform hooshvare keys for each <see cref="HelpDeskAiWorkspacePurpose"/>.
/// </summary>
public static class HelpDeskAiWorkspacePurposeHooshvareDefaults
{
    public static IReadOnlyList<HelpDeskAiWorkspacePurpose> AllPurposes { get; } =
    [
        HelpDeskAiWorkspacePurpose.Default,
        HelpDeskAiWorkspacePurpose.RagIndexing,
        HelpDeskAiWorkspacePurpose.LiveChat,
        HelpDeskAiWorkspacePurpose.Ticketing,
        HelpDeskAiWorkspacePurpose.ContentEditing
    ];

    public static string GetDefaultHooshvareKey(HelpDeskAiWorkspacePurpose purpose)
    {
        return purpose switch
        {
            HelpDeskAiWorkspacePurpose.ContentEditing => PlatformHooshvareKeys.HelpDeskKbArticleEditor,
            HelpDeskAiWorkspacePurpose.RagIndexing => PlatformHooshvareKeys.HelpDeskKbArticleEditor,
            HelpDeskAiWorkspacePurpose.LiveChat => PlatformHooshvareKeys.HelpDeskVisitorSupport,
            HelpDeskAiWorkspacePurpose.Ticketing => PlatformHooshvareKeys.HelpDeskAgentReply,
            _ => PlatformHooshvareKeys.HelpDeskVisitorSupport
        };
    }
}
