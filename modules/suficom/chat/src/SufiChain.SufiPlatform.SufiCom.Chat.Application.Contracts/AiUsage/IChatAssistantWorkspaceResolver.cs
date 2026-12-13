using Volo.Abp.Application.Services;

namespace SufiChain.SufiPlatform.SufiCom.Chat.AiUsage;

/// <summary>
/// Resolves which platform AI workspace should power an assistant conversation.
/// Host integrations may route by session metadata, links, or access mode before falling back to the tenant default.
/// </summary>
public interface IChatAssistantWorkspaceResolver : IApplicationService
{
    Task<string?> ResolveWorkspaceNameAsync(ChatAssistantWorkspaceResolveContext context);

    Task<ChatAssistantWorkspaceResolution> ResolveAsync(ChatAssistantWorkspaceResolveContext context);
}

/// <summary>
/// Workspace id and name chosen for an assistant conversation.
/// </summary>
public class ChatAssistantWorkspaceResolution
{
    public Guid? WorkspaceId { get; set; }

    public string? WorkspaceName { get; set; }
}

/// <summary>
/// Input for workspace resolution.
/// </summary>
public class ChatAssistantWorkspaceResolveContext
{
    public Guid? SessionId { get; set; }

    public Guid? AssistantWorkspaceId { get; set; }

    public string? AssistantWorkspaceName { get; set; }

    public AccessMode AccessMode { get; set; }

    public ConversationKind ConversationKind { get; set; }

    public string? LinkedEntityType { get; set; }

    public string? LinkedEntityId { get; set; }

    /// <summary>
    /// Optional explicit workspace override (for example Chat Bot <c>AiWorkspaceName</c>).
    /// </summary>
    public string? ExplicitWorkspaceName { get; set; }

    /// <summary>
    /// Optional hooshvare id from Chat assistant selection or session metadata.
    /// </summary>
    public Guid? AssistantId { get; set; }
}
