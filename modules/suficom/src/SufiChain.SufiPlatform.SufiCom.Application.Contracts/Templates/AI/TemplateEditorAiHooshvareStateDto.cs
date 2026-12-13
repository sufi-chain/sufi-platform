namespace SufiChain.SufiPlatform.SufiCom.Templates.AI;

public class TemplateEditorAiHooshvareStateDto
{
    public Guid? HooshvareId { get; set; }

    public Guid? WorkspaceId { get; set; }

    public string DisplayName { get; set; } = string.Empty;

    public string? WorkspaceName { get; set; }

    public bool IsConfigured { get; set; }

    public bool IsAvailable { get; set; }

    public bool PersistChatSession { get; set; }

    public bool AllowUserModelSelection { get; set; }

    public bool AllowComposerEmoji { get; set; } = true;

    public bool AllowComposerAudio { get; set; }

    public bool AllowComposerAttachment { get; set; }

    public bool AllowComposerContext { get; set; }

    public int PromptVersion { get; set; }

    public List<string> ShortcutPrompts { get; set; } = new();
}
