namespace SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.AI;

/// <summary>
/// Catalog fields the article editor needs from the Content Editing hooshvare.
/// </summary>
public class ArticleEditorHooshvareDto
{
    public Guid Id { get; set; }

    public string? Key { get; set; }

    public string DisplayName { get; set; } = string.Empty;

    public Guid WorkspaceId { get; set; }

    public string WorkspaceName { get; set; } = string.Empty;

    public bool AllowUserModelSelection { get; set; }

    public bool AllowComposerEmoji { get; set; } = true;

    public bool AllowComposerAudio { get; set; }

    public bool AllowComposerAttachment { get; set; }

    public bool AllowComposerContext { get; set; }

    public string? ShortcutPromptsJson { get; set; }
}
