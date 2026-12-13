using SufiChain.SufiPlatform.SufiCom.Chat.Settings;

namespace SufiChain.SufiPlatform.SufiCom.Chat.AiUsage;

public class ChatAssistantAvailabilityDto
{
    public bool IsAvailable { get; set; }

    public string? ReasonCode { get; set; }

    public string? MessageKey { get; set; }

    public List<string> RequiredFeatures { get; set; } = new();

    public List<string> EnabledFeatures { get; set; } = new();

    public string? DefaultWorkspaceName { get; set; }

    /// <summary>
    /// Seconds the messenger waits for an assistant reply before the unavailable state.
    /// </summary>
    public int ResponseWaitSeconds { get; set; } = ChatAiResponseWait.DefaultSeconds;

    public List<ChatAssistantPickerOptionDto> Assistants { get; set; } = new();
}

public class ChatAssistantPickerOptionDto
{
    public Guid Id { get; set; }

    public string DisplayName { get; set; } = string.Empty;

    public Guid WorkspaceId { get; set; }

    public string WorkspaceName { get; set; } = string.Empty;

    public bool IsDefault { get; set; }

    public string? Key { get; set; }

    public string? ShortcutPromptsJson { get; set; }

    public bool AllowUserModelSelection { get; set; }

    public bool AllowComposerEmoji { get; set; } = true;

    public bool AllowComposerAudio { get; set; }

    public bool AllowComposerAttachment { get; set; }

    public bool AllowComposerContext { get; set; }
}
