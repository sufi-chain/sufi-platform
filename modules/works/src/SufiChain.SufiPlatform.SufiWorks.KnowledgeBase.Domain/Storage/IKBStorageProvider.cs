using SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Projects;

namespace SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Storage;

/// <summary>
/// Abstraction for storing and retrieving KB article markdown content.
/// Implementations: LocalOnlyStorageProvider (Phase 4), GitBackedStorageProvider (Phase 11).
/// </summary>
public interface IKBStorageProvider
{
    /// <summary>
    /// Read article content from storage.
    /// </summary>
    Task<string> ReadArticleContentAsync(
        Guid projectId,
        Guid articleId,
        string languageCode,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Write article content to storage.
    /// </summary>
    Task WriteArticleContentAsync(
        Guid projectId,
        Guid articleId,
        string languageCode,
        string content,
        string? commitMessage = null,
        CancellationToken cancellationToken = default);

    Task<KBStorageWriteResult> WriteArticleContentWithResultAsync(
        Guid projectId,
        Guid articleId,
        string languageCode,
        string content,
        string? commitMessage = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Delete article content from storage.
    /// </summary>
    Task DeleteArticleContentAsync(
        Guid projectId,
        Guid articleId,
        string languageCode,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Check if article content exists in storage.
    /// </summary>
    Task<bool> ArticleContentExistsAsync(
        Guid projectId,
        Guid articleId,
        string languageCode,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Get all available languages for an article in storage.
    /// </summary>
    Task<List<string>> GetArticleLanguagesAsync(
        Guid projectId,
        Guid articleId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Get storage type (None, LocalOnly, or GitBacked).
    /// </summary>
    StorageType GetStorageType();
}
