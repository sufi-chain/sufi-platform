namespace SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.AI;

public class EditorAiSessionDto
{
    public Guid SessionId { get; set; }

    public Guid ArticleId { get; set; }

    public Guid ProjectId { get; set; }

    public Guid? HooshvareId { get; set; }

    public string HooshvareName { get; set; } = string.Empty;

    public Guid? WorkspaceId { get; set; }

    public string WorkspaceName { get; set; } = string.Empty;

    public string Purpose { get; set; } = string.Empty;

    public string Title { get; set; } = string.Empty;

    public string AccessMode { get; set; } = string.Empty;

    public string ConversationKind { get; set; } = string.Empty;

    public string ChannelOrigin { get; set; } = string.Empty;

}
