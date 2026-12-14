using SufiChain.SufiPlatform.SufiCom.Chat.Messages;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Composer;

public class ChatComposerSendRequest
{
    public string Body { get; set; } = string.Empty;

    public List<Guid> AttachmentFileIds { get; set; } = new();

    public ChatMessageMetadataModel? Metadata { get; set; }

    public Guid? ModelConfigurationId { get; set; }

    public string? ReasoningEffort { get; set; }

    /// <summary>When true, the host should persist the message as an internal note.</summary>
    public bool IsInternal { get; set; }
}
