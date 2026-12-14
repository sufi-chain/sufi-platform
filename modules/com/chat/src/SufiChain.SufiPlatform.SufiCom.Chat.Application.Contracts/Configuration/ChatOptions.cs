using SufiChain.SufiPlatform.FileManager.Configuration;
using SufiChain.SufiPlatform.FileManager.FileTypes;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Configuration;

/// <summary>
/// Chat module startup options.
/// </summary>
public class ChatOptions
{
    /// <summary>
    /// Whether to seed the default Chat attachments file structure when FileManager is configured.
    /// </summary>
    public bool SeedFileStructure { get; set; } = true;

    /// <summary>
    /// 9.4 (sufi-chain#340): 0 (the default) means no wall-clock limit on a hooshvare assistant turn.
    /// A turn ends only when the user stops, the session/circuit closes, or the app shuts down.
    /// Set a positive value only to opt back in to a hard deadline.
    /// </summary>
    public int AssistantTurnTimeoutSeconds { get; set; } = 0;

    /// <summary>
    /// Registers the shared <see cref="ChatFileStructureKeys.Attachments"/> structure with FileManager.
    /// Files are scoped by <see cref="ChatEntityTypes.Session"/> and session id — not per-session structure keys.
    /// </summary>
    public void AddDefaultFileStructure(FileManagerOptions fileManagerOptions)
    {
        fileManagerOptions.DefineStructure(ChatFileStructureKeys.Attachments)
            .WithDisplayNameKey("Structure:ChatAttachments:DisplayName")
            .WithDescriptionKey("Structure:ChatAttachments:Description")
            .WithLocalizationResource("Chat")
            .ForFileTypes(FileType.Image | FileType.Video | FileType.Document | FileType.Audio)
            .AlsoAllowMimeTypes("audio/webm;codecs=opus")
            .WithMaxSize(10.MB())
            .MultipleFiles()
            .GenerateThumbnail(true, 200, 200)
            .EnableWebPConversion(true, 80)
            .ResizeLargeImages(true)
            .IsPublic(false)
            .IsStatic(true);
    }
}
