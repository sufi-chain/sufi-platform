using SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Projects;
using Volo.Abp;
using Volo.Abp.Domain.Services;

namespace SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Storage;

public class DatabaseOnlyStorageProvider : DomainService, IKBStorageProvider
{
    public virtual Task<string> ReadArticleContentAsync(
        Guid projectId,
        Guid articleId,
        string languageCode,
        CancellationToken cancellationToken = default)
    {
        throw new BusinessException(KnowledgeBaseErrorCodes.ArticleContentNotFound)
            .WithData("ArticleId", articleId)
            .WithData("LanguageCode", languageCode)
            .WithData("StorageType", StorageType.None);
    }

    public virtual Task WriteArticleContentAsync(
        Guid projectId,
        Guid articleId,
        string languageCode,
        string content,
        string? commitMessage = null,
        CancellationToken cancellationToken = default)
    {
        return Task.CompletedTask;
    }

    public virtual Task<KBStorageWriteResult> WriteArticleContentWithResultAsync(
        Guid projectId,
        Guid articleId,
        string languageCode,
        string content,
        string? commitMessage = null,
        CancellationToken cancellationToken = default)
    {
        return Task.FromResult(KBStorageWriteResult.DatabaseOnly());
    }

    public virtual Task DeleteArticleContentAsync(
        Guid projectId,
        Guid articleId,
        string languageCode,
        CancellationToken cancellationToken = default)
    {
        return Task.CompletedTask;
    }

    public virtual Task<bool> ArticleContentExistsAsync(
        Guid projectId,
        Guid articleId,
        string languageCode,
        CancellationToken cancellationToken = default)
    {
        return Task.FromResult(false);
    }

    public virtual Task<List<string>> GetArticleLanguagesAsync(
        Guid projectId,
        Guid articleId,
        CancellationToken cancellationToken = default)
    {
        return Task.FromResult(new List<string>());
    }

    public virtual StorageType GetStorageType()
    {
        return StorageType.None;
    }
}
