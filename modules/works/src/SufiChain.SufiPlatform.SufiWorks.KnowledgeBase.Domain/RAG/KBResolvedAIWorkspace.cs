namespace SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.RAG;

public class KBResolvedAIWorkspace
{
    public Guid WorkspaceId { get; init; }

    public Guid? HooshvareId { get; init; }

    public string HooshvareName { get; init; } = string.Empty;

    /// <summary>Display-only label resolved from <see cref="WorkspaceId"/>.</summary>
    public string WorkspaceName { get; init; } = string.Empty;

    public string Purpose { get; init; } = string.Empty;
}
