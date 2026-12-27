namespace SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Articles;

/// <summary>
/// Tenant public origin for console links. A verified custom domain wins; otherwise the configured public host.
/// </summary>
public interface IKnowledgeBasePublicUrlResolver
{
    Task<string?> ResolveBaseAsync();
}
