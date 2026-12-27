namespace SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.RAG;

public interface IKBProjectAIWorkspaceResolver
{
    Task<KBResolvedAIWorkspace?> ResolveRagWorkspaceAsync(
        Guid projectId,
        CancellationToken cancellationToken = default);

    Task<string?> ResolveRagWorkspaceNameAsync(
        Guid projectId,
        CancellationToken cancellationToken = default);
}
