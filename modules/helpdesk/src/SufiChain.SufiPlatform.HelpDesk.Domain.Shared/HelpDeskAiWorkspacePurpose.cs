namespace SufiChain.SufiPlatform.HelpDesk;

/// <summary>
/// Purpose of an AI workspace assignment within HelpDesk.
/// </summary>
public enum HelpDeskAiWorkspacePurpose
{
    Default = 0,
    RagIndexing = 1,
    LiveChat = 2,
    Ticketing = 3,
    // 4 is retired. Do not reuse it.
    ContentEditing = 5
}
